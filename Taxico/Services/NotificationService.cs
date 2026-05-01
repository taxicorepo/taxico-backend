using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Taxico.Data;
using Taxico.Services.Interfaces;

namespace Taxico.Services;

public class NotificationService(
    IHttpClientFactory httpClientFactory,
    TaxicoDbContext db,
    IConfiguration configuration,
    ILogger<NotificationService> logger) : INotificationService
{
    private readonly string _appId = configuration["OneSignal:AppId"] ?? "";
    private readonly string _apiKey = configuration["OneSignal:RestApiKey"] ?? "";

    public async Task SendToPlayerAsync(
        string playerId, string title, string body,
        IDictionary<string, string>? data = null, CancellationToken ct = default)
    {
        await SendNotificationAsync(new[] { playerId }, title, body, data, ct);
    }

    public async Task SendToUserAsync(
        Guid userId, string title, string body,
        IDictionary<string, string>? data = null, CancellationToken ct = default)
    {
        var playerIds = await db.DeviceTokens
            .Where(dt => dt.UserId == userId && dt.IsActive)
            .Select(dt => dt.PlayerId)
            .ToListAsync(ct);

        if (playerIds.Count == 0)
        {
            logger.LogDebug("Kullanıcı {UserId} için aktif device token bulunamadı.", userId);
            return;
        }

        await SendNotificationAsync(playerIds, title, body, data, ct);
    }

    public async Task SendToMultipleUsersAsync(
        IEnumerable<Guid> userIds, string title, string body,
        IDictionary<string, string>? data = null, CancellationToken ct = default)
    {
        var idList = userIds.ToList();
        var playerIds = await db.DeviceTokens
            .Where(dt => idList.Contains(dt.UserId) && dt.IsActive)
            .Select(dt => dt.PlayerId)
            .ToListAsync(ct);

        if (playerIds.Count == 0) return;

        await SendNotificationAsync(playerIds, title, body, data, ct);
    }

    private async Task SendNotificationAsync(
        IEnumerable<string> playerIds, string title, string body,
        IDictionary<string, string>? data, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_appId) || string.IsNullOrEmpty(_apiKey))
        {
            logger.LogInformation("[MOCK NOTIFICATION] Title: {Title} | Body: {Body}", title, body);
            return;
        }

        var payload = new
        {
            app_id = _appId,
            include_player_ids = playerIds,
            headings = new { en = title, tr = title },
            contents = new { en = body, tr = body },
            data
        };

        var client = httpClientFactory.CreateClient("OneSignal");
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var response = await client.PostAsync("notifications", content, ct);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(ct);
                logger.LogWarning("OneSignal bildirim gönderilemedi: {Error}", err);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "OneSignal bildirimi gönderilirken hata oluştu.");
        }
    }
}
