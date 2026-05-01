using Taxico.DTOs.Rides;
using Taxico.Enums;

namespace Taxico.Services.Interfaces;

public interface IFareCalculationService
{
    Task<FareEstimateDto> EstimateFareAsync(
        double originLat, double originLng,
        double destLat, double destLng,
        RideType rideType,
        string city,
        CancellationToken ct = default);

    decimal CalculateSoloFare(decimal baseFare, decimal perKmRate, decimal perMinRate, decimal distanceKm, int durationMin, decimal surgeMultiplier);
    
    (decimal passengerOneFare, decimal passengerTwoFare) CalculateSharedFares(
        decimal perKmRate, decimal perMinRate, decimal surgeMultiplier,
        decimal exclusiveOneKm, int exclusiveOneMin,
        decimal sharedKm, int sharedMin,
        decimal exclusiveTwoKm, int exclusiveTwoMin);

    decimal CalculateEarlyDropoffFare(decimal perKmRate, decimal perMinRate, decimal travelledKm, int travelledMin, decimal surgeMultiplier);
}
