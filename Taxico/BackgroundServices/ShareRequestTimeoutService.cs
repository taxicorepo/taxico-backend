using Microsoft.EntityFrameworkCore;
using Taxico.Data;
using Taxico.Enums;
using Taxico.Services.Interfaces;

namespace Taxico.BackgroundServices;

public class ShareRequestTimeoutService(
    IServiceScopeFactory scopeFactory,
    ILogger<ShareRequestTimeoutService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ShareRequestTimeoutService başlatıldı.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredRequestsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "ShareRequestTimeoutService hata oluştu.");
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    private async Task ProcessExpiredRequestsAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaxicoDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var expired = await db.ShareRequests
            .Where(sr => sr.Status == ShareRequestStatus.Pending && sr.ExpiresAt <= DateTimeOffset.UtcNow)
            .ToListAsync(ct);

        if (expired.Count == 0) return;

        foreach (var req in expired)
        {
            req.Status = ShareRequestStatus.TimedOut;

            await notificationService.SendToUserAsync(req.RequestingPassengerId,
                "Paylaşım Teklifi Süresi Doldu",
                "Paylaşım teklifiniz yanıtlanmadı. Yeni bir taksi aranıyor.",
                null, ct);
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("{Count} süresi dolmuş paylaşım talebi kapatıldı.", expired.Count);
    }
}
