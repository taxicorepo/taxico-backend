namespace Taxico.DTOs.Drivers;

public record RegisterDriverRequest(
    string LicenseNumber,
    DateOnly LicenseExpiry,
    string City);

public record UpdateDriverLocationRequest(
    double Latitude,
    double Longitude);

public record ToggleOnlineRequest(bool IsOnline);

public record RegisterVehicleRequest(
    string Plate,
    string Brand,
    string Model,
    short Year,
    string Color,
    short PassengerCapacity,
    string? PhotoUrl);

public record UploadDocumentRequest(
    string DocType,
    string FileUrl,
    DateOnly? ExpiryDate);
