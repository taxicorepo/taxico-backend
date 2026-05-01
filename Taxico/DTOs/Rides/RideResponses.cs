using Taxico.Enums;

namespace Taxico.DTOs.Rides;

public record RideDto(
    Guid Id,
    Guid? DriverId,
    string? DriverName,
    string? DriverPhoto,
    decimal? DriverRating,
    VehicleInfoDto? Vehicle,
    RideType RideType,
    RideStatus Status,
    short MaxPassengers,
    short CurrentPassengers,
    string OriginAddress,
    string DestinationAddress,
    double OriginLat,
    double OriginLng,
    double DestinationLat,
    double DestinationLng,
    decimal? TotalDistanceKm,
    short? TotalDurationMin,
    decimal? BaseFare,
    decimal SurgeMultiplier,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset CreatedAt,
    IEnumerable<PassengerInfoDto> Passengers);

public record VehicleInfoDto(
    string Plate,
    string Brand,
    string Model,
    string Color,
    string? PhotoUrl);

public record PassengerInfoDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string? Photo,
    PassengerStatus Status,
    string PickupAddress,
    string DropoffAddress,
    decimal FinalFare);

public record FareEstimateDto(
    decimal BaseFare,
    decimal SurgeMultiplier,
    decimal TotalFare,
    decimal? SharedFare,
    decimal DistanceKm,
    int DurationMin,
    string Currency = "TRY");

public record RideHistoryDto(
    Guid Id,
    RideType RideType,
    RideStatus Status,
    string OriginAddress,
    string DestinationAddress,
    decimal? FinalFare,
    string? DriverName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);
