namespace Taxico.DTOs.Auth;

public record TokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAt,
    UserDto User);

public record UserDto(
    Guid Id,
    string Phone,
    string FullName,
    string? Email,
    string? ProfilePhoto,
    IList<string> Roles,
    bool PhoneVerified);
