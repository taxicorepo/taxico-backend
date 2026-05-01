using Microsoft.EntityFrameworkCore;
using Taxico.Data;
using Taxico.DTOs.Rides;
using Taxico.Enums;
using Taxico.Services.Interfaces;

namespace Taxico.Services;

public class FareCalculationService(
    TaxicoDbContext db,
    ILogger<FareCalculationService> logger) : IFareCalculationService
{
    public async Task<FareEstimateDto> EstimateFareAsync(
        double originLat, double originLng,
        double destLat, double destLng,
        RideType rideType,
        string city,
        CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;

        var today = DateOnly.FromDateTime(now.UtcDateTime);

        var rule = await db.PricingRules
            .Where(r => r.City == city && r.RideType == rideType && r.IsActive
                        && r.ValidFrom <= today && (r.ValidUntil == null || r.ValidUntil >= today))
            .OrderByDescending(r => r.ValidFrom)
            .FirstOrDefaultAsync(ct);

        if (rule is null)
            throw new KeyNotFoundException($"'{city}' şehri için '{rideType}' türünde aktif fiyatlandırma kuralı bulunamadı.");

        var distanceKm = CalculateHaversineDistance(originLat, originLng, destLat, destLng);
        var durationMin = (int)(distanceKm / 30.0 * 60);

        var surge = IsSurgeHour(now.Hour, rule.SurgeStartHour, rule.SurgeEndHour)
            ? rule.SurgeMultiplier : 1.00m;

        var totalFare = CalculateSoloFare(rule.BaseFare, rule.PerKmRate, rule.PerMinuteRate,
            (decimal)distanceKm, durationMin, surge);

        decimal? sharedFare = rideType == RideType.Shared
            ? Math.Round(totalFare * 0.6m, 2)
            : null;

        return new FareEstimateDto(
            rule.BaseFare, surge, totalFare, sharedFare,
            (decimal)distanceKm, durationMin);
    }

    public decimal CalculateSoloFare(decimal baseFare, decimal perKmRate, decimal perMinRate,
        decimal distanceKm, int durationMin, decimal surgeMultiplier)
    {
        var fare = baseFare + (perKmRate * distanceKm) + (perMinRate * durationMin);
        return Math.Round(fare * surgeMultiplier, 2);
    }

    public (decimal passengerOneFare, decimal passengerTwoFare) CalculateSharedFares(
        decimal perKmRate, decimal perMinRate, decimal surgeMultiplier,
        decimal exclusiveOneKm, int exclusiveOneMin,
        decimal sharedKm, int sharedMin,
        decimal exclusiveTwoKm, int exclusiveTwoMin)
    {
        decimal exclusiveOneCost = (perKmRate * exclusiveOneKm) + (perMinRate * exclusiveOneMin);
        decimal sharedCost = (perKmRate * sharedKm) + (perMinRate * sharedMin);
        decimal exclusiveTwoCost = (perKmRate * exclusiveTwoKm) + (perMinRate * exclusiveTwoMin);

        var fareOne = (exclusiveOneCost + (sharedCost / 2m) + exclusiveOneCost) * surgeMultiplier;
        var fareTwo = (sharedCost / 2m + exclusiveTwoCost) * surgeMultiplier;

        return (Math.Round(fareOne, 2), Math.Round(fareTwo, 2));
    }

    public decimal CalculateEarlyDropoffFare(decimal perKmRate, decimal perMinRate,
        decimal travelledKm, int travelledMin, decimal surgeMultiplier)
    {
        var fare = (perKmRate * travelledKm) + (perMinRate * travelledMin);
        return Math.Round(fare * surgeMultiplier, 2);
    }

    private static double CalculateHaversineDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRad(double deg) => deg * Math.PI / 180;

    private static bool IsSurgeHour(int currentHour, short? surgeStart, short? surgeEnd)
    {
        if (surgeStart is null || surgeEnd is null) return false;
        if (surgeStart <= surgeEnd)
            return currentHour >= surgeStart && currentHour < surgeEnd;
        return currentHour >= surgeStart || currentHour < surgeEnd;
    }
}
