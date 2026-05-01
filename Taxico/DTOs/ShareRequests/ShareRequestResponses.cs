using Taxico.Enums;

namespace Taxico.DTOs.ShareRequests;

public record ShareRequestDto(
    Guid Id,
    Guid RideId,
    string RequestingPassengerName,
    string? RequestingPassengerPhoto,
    string PickupAddress,
    string DropoffAddress,
    double PickupLat,
    double PickupLng,
    double DropoffLat,
    double DropoffLng,
    decimal? DetourDistanceKm,
    short? DetourDurationMin,
    decimal? PriceDiscountPct,
    decimal NewFareForExisting,
    ShareRequestStatus Status,
    DateTimeOffset ExpiresAt,
    DateTimeOffset CreatedAt);
