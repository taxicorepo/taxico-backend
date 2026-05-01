using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Taxico.Data;
using Taxico.Services.Interfaces;

namespace Taxico.BackgroundServices;

public class DriverLocationCleanupService(
    IServiceScopeFactory scopeFactory,
    IConnectionMultiplexer redis,
    ILogger<DriverLocationCleanupService> logger) : BackgroundService
{
    private readonly IDatabase _redisDb = redis.GetDatabase();
    private const string GeoKey = "driver_locations";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("DriverLocationCleanupService başlatıldı.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOfflineDriversAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "DriverLocationCleanupService hata oluştu.");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task CleanupOfflineDriversAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaxicoDbContext>();

        var onlineDrivers = await db.Drivers
            .Where(d => d.IsOnline)
            .Select(d => d.Id)
            .ToListAsync(ct);

        foreach (var driverId in onlineDrivers)
        {
            var ttlExists = await _redisDb.KeyExistsAsync($"driver_location_ttl:{driverId}");
            if (!ttlExists)
            {
                var driver = await db.Drivers.FindAsync([driverId], ct);
                if (driver is null) continue;

                driver.IsOnline = false;
                driver.UpdatedAt = DateTimeOffset.UtcNow;

                await _redisDb.GeoRemoveAsync(GeoKey, driverId.ToString());
                logger.LogInformation("Şoför çevrimdışı işaretlendi (TTL süresi doldu): {DriverId}", driverId);
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
