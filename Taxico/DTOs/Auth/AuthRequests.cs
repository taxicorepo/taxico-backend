namespace Taxico.DTOs.Auth;

public record SendOtpRequest(string Phone);

public record VerifyOtpRequest(string Phone, string Code);

public record RefreshTokenRequest(string RefreshToken);

public record RegisterRequest(
    string Phone,
    string FullName,
    string Password,
    string? Email = null);

public record LoginRequest(string Phone, string Password);

public record RegisterDriverOtpRequest(
    string Phone,
    string FullName,
    string LicenseNumber,
    DateOnly LicenseExpiry,
    string City);
