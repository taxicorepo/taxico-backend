using GoogleApi;
using GoogleApi.Entities.Maps.Directions.Request;
using GoogleApi.Entities.Maps.Directions.Response;
using Microsoft.EntityFrameworkCore;
using Taxico.Data;
using Taxico.Entities;
using Taxico.Services.Interfaces;
using RequestWayPoint = GoogleApi.Entities.Maps.Directions.Request.WayPoint;

namespace Taxico.Services;

public class RouteCompatibilityService(
    IConfiguration configuration,
    TaxicoDbContext db,
    IFareCalculationService fareService,
    ILogger<RouteCompatibilityService> logger) : IRouteCompatibilityService
{
    private const double MaxDetourPct = 0.20;
    private const int MaxDetourMinutes = 8;

    public async Task<RouteCompatibilityResult> CheckCompatibilityAsync(
        Ride existingRide,
        double requestingPickupLat, double requestingPickupLng,
        double requestingDropoffLat, double requestingDropoffLng,
        CancellationToken ct = default)
    {
        var apiKey = configuration["Google:MapsApiKey"];

        var existingDistance = existingRide.TotalDistanceKm ?? 0m;
        var existingDuration = existingRide.TotalDurationMin ?? 0;

        DirectionsResponse? response = null;
        if (!string.IsNullOrEmpty(apiKey))
        {
            try
            {
                var originCoord = new GoogleApi.Entities.Maps.Common.CoordinateEx(
                    existingRide.OriginLocation.Y, existingRide.OriginLocation.X);
                var destCoord = new GoogleApi.Entities.Maps.Common.CoordinateEx(
                    existingRide.DestinationLocation.Y, existingRide.DestinationLocation.X);

                var request = new DirectionsRequest
                {
                    Key = apiKey,
                    Origin = new GoogleApi.Entities.Maps.Common.LocationEx(originCoord),
                    Destination = new GoogleApi.Entities.Maps.Common.LocationEx(destCoord),
                    WayPoints =
                    [
                        new RequestWayPoint(new GoogleApi.Entities.Maps.Common.LocationEx(
                            new GoogleApi.Entities.Maps.Common.CoordinateEx(requestingPickupLat, requestingPickupLng))),
                        new RequestWayPoint(new GoogleApi.Entities.Maps.Common.LocationEx(
                            new GoogleApi.Entities.Maps.Common.CoordinateEx(requestingDropoffLat, requestingDropoffLng)))
                    ]
                };

                response = await GoogleMaps.Directions.QueryAsync(request, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Google Directions API çağrısı başarısız, haversine tahmini kullanılıyor.");
            }
        }

        decimal newRouteDistance;
        int newRouteDuration;

        if (response?.Routes?.Any() == true)
        {
            var route = response.Routes.First();
            newRouteDistance = (decimal)(route.Legs.Sum(l => l.Distance.Value) / 1000.0);
            newRouteDuration = route.Legs.Sum(l => l.Duration.Value) / 60;
        }
        else
        {
            newRouteDistance = existingDistance +
                (decimal)HaversineKm(existingRide.OriginLocation.Y, existingRide.OriginLocation.X, requestingPickupLat, requestingPickupLng) +
                (decimal)HaversineKm(requestingPickupLat, requestingPickupLng, requestingDropoffLat, requestingDropoffLng);
            newRouteDuration = existingDuration + (int)(newRouteDistance - existingDistance) / 30 * 60;
        }

        var detourKm = newRouteDistance - existingDistance;
        var detourMin = (short)Math.Max(0, newRouteDuration - existingDuration);

        var detourPct = existingDistance > 0 ? (double)detourKm / (double)existingDistance : 1;
        var isCompatible = detourPct <= MaxDetourPct && detourMin <= MaxDetourMinutes;

        if (!isCompatible)
            return new RouteCompatibilityResult(false, 0, 0, 0, 0, 0);

        var discountPct = Math.Min(40, (decimal)(detourPct * 100));

        var rule = await db.PricingRules
            .Where(r => r.City == existingRide.Driver!.City && r.IsActive)
            .OrderByDescending(r => r.ValidFrom)
            .FirstOrDefaultAsync(ct);

        if (rule is null)
            return new RouteCompatibilityResult(false, 0, 0, 0, 0, 0);

        var existingPassenger = existingRide.Passengers.FirstOrDefault();
        var existingFare = existingPassenger?.FinalFare ?? 0;
        var newFareForExisting = Math.Round(existingFare * (1 - discountPct / 100m), 2);

        var requestingFare = fareService.CalculateEarlyDropoffFare(
            rule.PerKmRate, rule.PerMinuteRate,
            (decimal)HaversineKm(requestingPickupLat, requestingPickupLng, requestingDropoffLat, requestingDropoffLng),
            (int)HaversineKm(requestingPickupLat, requestingPickupLng, requestingDropoffLat, requestingDropoffLng) / 30 * 60,
            existingRide.SurgeMultiplier);

        return new RouteCompatibilityResult(true, detourKm, detourMin, discountPct, newFareForExisting, requestingFare);
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLon = (lon2 - lon1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
