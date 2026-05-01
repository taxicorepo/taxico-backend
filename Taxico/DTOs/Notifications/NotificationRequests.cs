namespace Taxico.DTOs.Notifications;

public record RegisterDeviceTokenRequest(
    string PlayerId,
    string Platform,
    string? DeviceModel,
    string? OsVersion,
    string? AppVersion);
