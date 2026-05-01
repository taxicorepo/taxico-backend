using Taxico.DTOs.ShareRequests;
using Taxico.Entities;

namespace Taxico.Services.Interfaces;

public record RouteCompatibilityResult(
    bool IsCompatible,
    decimal DetourDistanceKm,
    short DetourDurationMin,
    decimal DiscountPct,
    decimal NewFareForExisting,
    decimal FareForRequesting);

public interface IRouteCompatibilityService
{
    Task<RouteCompatibilityResult> CheckCompatibilityAsync(
        Ride existingRide,
        double requestingPickupLat, double requestingPickupLng,
        double requestingDropoffLat, double requestingDropoffLng,
        CancellationToken ct = default);
}
