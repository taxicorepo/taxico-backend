namespace Taxico.DTOs.Users;

public record UpdateProfileRequest(
    string? FullName,
    string? Email,
    string? PreferredLanguage);

public record SavedAddressRequest(
    string Label,
    string Title,
    double Latitude,
    double Longitude,
    bool IsDefault);
