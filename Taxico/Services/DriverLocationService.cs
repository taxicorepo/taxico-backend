using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using StackExchange.Redis;
using Taxico.Data;
using Taxico.DTOs.Drivers;
using Taxico.Services.Interfaces;

namespace Taxico.Services;

public class DriverLocationService(
    IConnectionMultiplexer redis,
    TaxicoDbContext db,
    ILogger<DriverLocationService> logger) : IDriverLocationService
{
    private readonly IDatabase _redisDb = redis.GetDatabase();
    private const string GeoKey = "driver_locations";
    private const int LocationTtlSeconds = 60;

    public async Task UpdateLocationAsync(Guid driverId, double latitude, double longitude, CancellationToken ct = default)
    {
        await _redisDb.GeoAddAsync(GeoKey, longitude, latitude, driverId.ToString());

        var ttlKey = $"driver_location_ttl:{driverId}";
        await _redisDb.StringSetAsync(ttlKey, "1", TimeSpan.FromSeconds(LocationTtlSeconds));

        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.Id == driverId, ct);
        if (driver is null) return;

        driver.CurrentLocation = new Point(longitude, latitude) { SRID = 4326 };
        driver.LocationUpdatedAt = DateTimeOffset.UtcNow;
        driver.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveLocationAsync(Guid driverId, CancellationToken ct = default)
    {
        await _redisDb.GeoRemoveAsync(GeoKey, driverId.ToString());
        await _redisDb.KeyDeleteAsync($"driver_location_ttl:{driverId}");
    }

    public async Task<IEnumerable<NearbyDriverDto>> GetNearbyDriversAsync(
        double latitude, double longitude, double radiusKm, string city, CancellationToken ct = default)
    {
        var results = await _redisDb.GeoRadiusAsync(
            GeoKey, longitude, latitude,
            radiusKm * 1000,
            GeoUnit.Meters,
            order: Order.Ascending,
            options: GeoRadiusOptions.WithCoordinates | GeoRadiusOptions.WithDistance);

        if (results is null || results.Length == 0)
            return [];

        var driverIds = results
            .Select(r => Guid.TryParse(r.Member.ToString(), out var id) ? id : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();

        var drivers = await db.Drivers
            .Include(d => d.User)
            .Include(d => d.Vehicles.Where(v => v.IsActive))
            .Where(d => driverIds.Contains(d.Id) && d.IsApproved && d.IsOnline && d.City == city)
            .ToListAsync(ct);

        var nearbyList = new List<NearbyDriverDto>();
        foreach (var r in results)
        {
            if (!Guid.TryParse(r.Member.ToString(), out var driverId)) continue;
            var driver = drivers.FirstOrDefault(d => d.Id == driverId);
            if (driver is null) continue;

            var ttlExists = await _redisDb.KeyExistsAsync($"driver_location_ttl:{driverId}");
            if (!ttlExists) continue;

            var vehicle = driver.Vehicles.FirstOrDefault();
            nearbyList.Add(new NearbyDriverDto(
                driver.Id,
                driver.UserId,
                driver.User.FullName,
                driver.User.ProfilePhoto,
                driver.AvgRating,
                r.Distance.GetValueOrDefault() / 1000.0,
                r.Position?.Latitude ?? 0,
                r.Position?.Longitude ?? 0,
                vehicle is null ? null : new VehicleDto(
                    vehicle.Id, vehicle.Plate, vehicle.Brand, vehicle.Model,
                    vehicle.Year, vehicle.Color, vehicle.PassengerCapacity,
                    vehicle.IsActive, vehicle.PhotoUrl)));
        }

        return nearbyList;
    }

    public async Task<(double Latitude, double Longitude)?> GetLocationAsync(Guid driverId, CancellationToken ct = default)
    {
        var positions = await _redisDb.GeoPositionAsync(GeoKey, [driverId.ToString()]);
        if (positions is null || positions.Length == 0 || positions[0] is null)
            return null;

        return (positions[0]!.Value.Latitude, positions[0]!.Value.Longitude);
    }
}
