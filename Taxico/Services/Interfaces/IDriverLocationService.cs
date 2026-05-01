using Taxico.DTOs.Drivers;

namespace Taxico.Services.Interfaces;

public interface IDriverLocationService
{
    Task UpdateLocationAsync(Guid driverId, double latitude, double longitude, CancellationToken ct = default);
    Task RemoveLocationAsync(Guid driverId, CancellationToken ct = default);
    Task<IEnumerable<NearbyDriverDto>> GetNearbyDriversAsync(double latitude, double longitude, double radiusKm, string city, CancellationToken ct = default);
    Task<(double Latitude, double Longitude)?> GetLocationAsync(Guid driverId, CancellationToken ct = default);
}
