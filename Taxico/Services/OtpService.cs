using StackExchange.Redis;
using Taxico.Services.Interfaces;
using Twilio;
using Twilio.Rest.Api.V2010.Account;

namespace Taxico.Services;

public class OtpService(IConnectionMultiplexer redis, IConfiguration configuration, ILogger<OtpService> logger) : IOtpService
{
    private const int OtpExpirySeconds = 300;
    private readonly IDatabase _db = redis.GetDatabase();
    private readonly bool _isProduction = !configuration.GetValue<bool>("Otp:UseMockOtp");

    public async Task SendAsync(string phone, string code, CancellationToken ct = default)
    {
        if (_isProduction)
        {
            var accountSid = configuration["Twilio:AccountSid"]!;
            var authToken = configuration["Twilio:AuthToken"]!;
            var from = configuration["Twilio:FromNumber"]!;

            TwilioClient.Init(accountSid, authToken);
            await MessageResource.CreateAsync(
                body: $"Taxico doğrulama kodunuz: {code}",
                from: new Twilio.Types.PhoneNumber(from),
                to: new Twilio.Types.PhoneNumber(phone));
        }
        else
        {
            logger.LogInformation("[MOCK OTP] Phone: {Phone} Code: {Code}", phone, code);
        }
    }

    public async Task StoreOtpAsync(string phone, string code, CancellationToken ct = default)
    {
        var key = $"otp:{phone}";
        await _db.StringSetAsync(key, code, TimeSpan.FromSeconds(OtpExpirySeconds));
    }

    public async Task<bool> VerifyOtpAsync(string phone, string code, CancellationToken ct = default)
    {
        var key = $"otp:{phone}";
        var stored = await _db.StringGetAsync(key);
        if (!stored.HasValue || stored != code)
            return false;

        await _db.KeyDeleteAsync(key);
        return true;
    }

    private static string GenerateCode() =>
        Random.Shared.Next(100000, 999999).ToString();
}
