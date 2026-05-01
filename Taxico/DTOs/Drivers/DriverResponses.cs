using Taxico.Enums;

namespace Taxico.DTOs.Drivers;

public record DriverDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string? ProfilePhoto,
    string LicenseNumber,
    DateOnly LicenseExpiry,
    bool IsApproved,
    bool IsOnline,
    decimal AvgRating,
    int TotalRides,
    decimal TotalEarnings,
    decimal AcceptanceRate,
    string City,
    DriverLocationDto? CurrentLocation,
    IEnumerable<VehicleDto> Vehicles);

public record DriverLocationDto(double Latitude, double Longitude, DateTimeOffset? UpdatedAt);

public record VehicleDto(
    Guid Id,
    string Plate,
    string Brand,
    string Model,
    short Year,
    string Color,
    short PassengerCapacity,
    bool IsActive,
    string? PhotoUrl);

public record DriverDocumentDto(
    Guid Id,
    string DocType,
    string FileUrl,
    DocumentStatus Status,
    DateOnly? ExpiryDate,
    string? RejectionNote,
    DateTimeOffset CreatedAt);

public record NearbyDriverDto(
    Guid DriverId,
    Guid UserId,
    string FullName,
    string? ProfilePhoto,
    decimal AvgRating,
    double DistanceKm,
    double Latitude,
    double Longitude,
    VehicleDto? ActiveVehicle);

public record DriverEarningsDto(
    decimal TodayEarnings,
    decimal WeekEarnings,
    decimal MonthEarnings,
    int TodayRides,
    int WeekRides,
    int MonthRides);
