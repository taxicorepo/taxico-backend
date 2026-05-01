namespace Taxico.DTOs.Users;

public record UserProfileDto(
    Guid Id,
    string Phone,
    string FullName,
    string? Email,
    string? ProfilePhoto,
    IList<string> Roles,
    bool PhoneVerified,
    bool IsActive,
    string PreferredLanguage,
    DateTimeOffset? LastSeenAt,
    DateTimeOffset CreatedAt,
    IEnumerable<SavedAddressDto> SavedAddresses);

public record SavedAddressDto(
    Guid Id,
    string Label,
    string Title,
    double Latitude,
    double Longitude,
    bool IsDefault);
