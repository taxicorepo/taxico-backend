using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Taxico.Services.Interfaces;

namespace Taxico.Hubs;

[Authorize]
public class RideHub(IDriverLocationService locationService, ILogger<RideHub> logger) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();
        logger.LogInformation("SignalR bağlantısı kuruldu: UserId={UserId}, ConnectionId={ConnId}",
            userId, Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = GetUserId();
        logger.LogInformation("SignalR bağlantısı kesildi: UserId={UserId}", userId);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinRideGroup(string rideId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"ride:{rideId}");
        logger.LogDebug("UserId={UserId} ride:{RideId} grubuna katıldı.", GetUserId(), rideId);
    }

    public async Task LeaveRideGroup(string rideId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"ride:{rideId}");
    }

    public async Task JoinDriverGroup(string driverId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"driver:{driverId}");
    }

    public async Task UpdateDriverLocation(string driverId, double latitude, double longitude)
    {
        var userId = GetUserId();
        if (!Guid.TryParse(driverId, out var driverGuid)) return;

        await locationService.UpdateLocationAsync(driverGuid, latitude, longitude);

        await Clients.Group($"driver:{driverId}").SendAsync("DriverLocationUpdated", new
        {
            driverId,
            latitude,
            longitude,
            updatedAt = DateTimeOffset.UtcNow
        });

        await Clients.OthersInGroup($"ride:{driverId}").SendAsync("DriverLocationUpdated", new
        {
            driverId,
            latitude,
            longitude,
            updatedAt = DateTimeOffset.UtcNow
        });
    }

    public async Task SendMessage(string rideId, string message)
    {
        var userId = GetUserId();
        await Clients.Group($"ride:{rideId}").SendAsync("ReceiveMessage", new
        {
            userId,
            message,
            sentAt = DateTimeOffset.UtcNow
        });
    }

    private Guid GetUserId()
    {
        var sub = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}
