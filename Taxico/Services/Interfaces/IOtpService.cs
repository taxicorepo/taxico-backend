namespace Taxico.Services.Interfaces;

public interface IOtpService
{
    Task SendAsync(string phone, string code, CancellationToken ct = default);
    Task StoreOtpAsync(string phone, string code, CancellationToken ct = default);
    Task<bool> VerifyOtpAsync(string phone, string code, CancellationToken ct = default);
}
