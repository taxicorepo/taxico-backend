using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Taxico.Data;
using Taxico.DTOs.Rides;
using Taxico.Entities;
using Taxico.Enums;
using Taxico.Hubs;
using Taxico.Services.Interfaces;

namespace Taxico.Services;

public class RideService(
    TaxicoDbContext db,
    IFareCalculationService fareService,
    IDriverLocationService locationService,
    INotificationService notificationService,
    IHubContext<RideHub> hubContext,
    ILogger<RideService> logger)
{
    public async Task<RideDto> CreateRideAsync(Guid passengerId, CreateRideRequest request, CancellationToken ct = default)
    {
        var driver = await db.Drivers
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == passengerId, ct);

        if (driver is not null)
            throw new InvalidOperationException("Şoförler yolculuk talep edemez.");

        var origin = new Point(request.OriginLng, request.OriginLat) { SRID = 4326 };
        var dest = new Point(request.DestinationLng, request.DestinationLat) { SRID = 4326 };

        var user = await db.Users.FindAsync([passengerId], ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        var driverRecord = await db.Drivers
            .Where(d => d.City != null)
            .FirstOrDefaultAsync(d => d.IsOnline && d.IsApproved, ct);

        var city = driverRecord?.City ?? "Istanbul";

        var fareEstimate = await fareService.EstimateFareAsync(
            request.OriginLat, request.OriginLng,
            request.DestinationLat, request.DestinationLng,
            request.RideType, city, ct);

        var ride = new Ride
        {
            RideType = request.RideType,
            Status = RideStatus.Searching,
            MaxPassengers = request.RideType == RideType.Solo ? (short)1 : request.MaxPassengers,
            CurrentPassengers = 1,
            OriginAddress = request.OriginAddress,
            DestinationAddress = request.DestinationAddress,
            OriginLocation = origin,
            DestinationLocation = dest,
            BaseFare = fareEstimate.BaseFare,
            SurgeMultiplier = fareEstimate.SurgeMultiplier
        };

        db.Rides.Add(ride);

        var passenger = new RidePassenger
        {
            RideId = ride.Id,
            UserId = passengerId,
            Status = PassengerStatus.Waiting,
            PickupAddress = request.OriginAddress,
            DropoffAddress = request.DestinationAddress,
            PickupLocation = origin,
            DropoffLocation = dest,
            FareAmount = fareEstimate.TotalFare,
            FinalFare = fareEstimate.TotalFare
        };

        db.RidePassengers.Add(passenger);
        await db.SaveChangesAsync(ct);

        await MatchNearestDriverAsync(ride, request.OriginLat, request.OriginLng, city, ct);

        return await GetRideDtoAsync(ride.Id, ct);
    }

    public async Task<RideDto> GetRideDtoAsync(Guid rideId, CancellationToken ct = default)
    {
        var ride = await db.Rides
            .Include(r => r.Driver).ThenInclude(d => d!.User)
            .Include(r => r.Vehicle)
            .Include(r => r.Passengers).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(r => r.Id == rideId, ct)
            ?? throw new KeyNotFoundException("Yolculuk bulunamadı.");

        return MapToDto(ride);
    }

    public async Task AcceptRideAsync(Guid driverId, Guid rideId, CancellationToken ct = default)
    {
        var driver = await db.Drivers
            .Include(d => d.Vehicles.Where(v => v.IsActive))
            .FirstOrDefaultAsync(d => d.Id == driverId, ct)
            ?? throw new KeyNotFoundException("Şoför bulunamadı.");

        if (!driver.IsApproved)
            throw new InvalidOperationException("Şoför henüz onaylanmamış.");

        var ride = await db.Rides
            .Include(r => r.Passengers).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(r => r.Id == rideId && r.Status == RideStatus.Searching, ct)
            ?? throw new KeyNotFoundException("Yolculuk bulunamadı veya artık uygun değil.");

        var vehicle = driver.Vehicles.FirstOrDefault()
            ?? throw new InvalidOperationException("Aktif araç bulunamadı.");

        ride.DriverId = driver.Id;
        ride.VehicleId = vehicle.Id;
        ride.Status = RideStatus.DriverAssigned;
        ride.UpdatedAt = DateTimeOffset.UtcNow;

        driver.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        foreach (var p in ride.Passengers)
        {
            await notificationService.SendToUserAsync(p.UserId,
                "Şoförünüz Yolda",
                $"Şoförünüz talebi kabul etti ve yola çıktı.",
                new Dictionary<string, string> { ["screen"] = "active_ride", ["rideId"] = rideId.ToString() },
                ct);
        }

        await hubContext.Clients.Group($"ride:{rideId}").SendAsync("RideStatusUpdated", new
        {
            rideId,
            status = RideStatus.DriverAssigned.ToString(),
            driverId = driver.Id
        }, ct);
    }

    public async Task StartRideAsync(Guid driverId, Guid rideId, CancellationToken ct = default)
    {
        var ride = await db.Rides
            .Include(r => r.Passengers).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(r => r.Id == rideId && r.DriverId == driverId, ct)
            ?? throw new KeyNotFoundException("Yolculuk bulunamadı.");

        if (ride.Status != RideStatus.DriverArrived)
            throw new InvalidOperationException("Yolculuk başlatılamaz, şoför henüz varmadı.");

        ride.Status = RideStatus.InProgress;
        ride.StartedAt = DateTimeOffset.UtcNow;
        ride.UpdatedAt = DateTimeOffset.UtcNow;

        foreach (var p in ride.Passengers.Where(p => p.Status == PassengerStatus.Waiting))
            p.Status = PassengerStatus.PickedUp;

        await db.SaveChangesAsync(ct);

        foreach (var p in ride.Passengers)
        {
            await notificationService.SendToUserAsync(p.UserId,
                "Yolculuk Başladı",
                "Yolculuğunuz başladı. İyi yolculuklar!",
                new Dictionary<string, string> { ["screen"] = "active_ride", ["rideId"] = rideId.ToString() },
                ct);
        }

        await hubContext.Clients.Group($"ride:{rideId}").SendAsync("RideStarted", new { rideId }, ct);
    }

    public async Task DriverArrivedAsync(Guid driverId, Guid rideId, CancellationToken ct = default)
    {
        var ride = await db.Rides
            .Include(r => r.Passengers)
            .FirstOrDefaultAsync(r => r.Id == rideId && r.DriverId == driverId, ct)
            ?? throw new KeyNotFoundException("Yolculuk bulunamadı.");

        ride.Status = RideStatus.DriverArrived;
        ride.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        foreach (var p in ride.Passengers.Where(p => p.Status == PassengerStatus.Waiting))
        {
            await notificationService.SendToUserAsync(p.UserId,
                "Şoförünüz Geldi",
                "Şoförünüz bekleme noktasında, lütfen araça binin.",
                new Dictionary<string, string> { ["screen"] = "active_ride", ["rideId"] = rideId.ToString() },
                ct);
        }

        await hubContext.Clients.Group($"ride:{rideId}").SendAsync("DriverArrived", new { rideId }, ct);
    }

    public async Task CompleteRideAsync(Guid driverId, Guid rideId, CancellationToken ct = default)
    {
        var ride = await db.Rides
            .Include(r => r.Driver)
            .Include(r => r.Passengers).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(r => r.Id == rideId && r.DriverId == driverId, ct)
            ?? throw new KeyNotFoundException("Yolculuk bulunamadı.");

        if (ride.Status != RideStatus.InProgress)
            throw new InvalidOperationException("Yolculuk tamamlanamaz.");

        ride.Status = RideStatus.Completed;
        ride.CompletedAt = DateTimeOffset.UtcNow;
        ride.UpdatedAt = DateTimeOffset.UtcNow;

        foreach (var p in ride.Passengers.Where(p => p.Status == PassengerStatus.PickedUp))
        {
            p.Status = PassengerStatus.DroppedOff;
            p.DroppedOffAt = DateTimeOffset.UtcNow;
            p.UpdatedAt = DateTimeOffset.UtcNow;
        }

        if (ride.Driver is not null)
        {
            ride.Driver.TotalRides++;
            ride.Driver.TotalEarnings += ride.Passengers.Sum(p => p.FinalFare);
            ride.Driver.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync(ct);

        foreach (var p in ride.Passengers)
        {
            await notificationService.SendToUserAsync(p.UserId,
                "Yolculuk Tamamlandı",
                $"Yolculuğunuz tamamlandı. Ücret: {p.FinalFare:F2} TRY",
                new Dictionary<string, string> { ["screen"] = "rating", ["rideId"] = rideId.ToString() },
                ct);
        }

        await hubContext.Clients.Group($"ride:{rideId}").SendAsync("RideCompleted", new { rideId }, ct);
    }

    public async Task CancelRideAsync(Guid userId, Guid rideId, string reason, CancellationToken ct = default)
    {
        var ride = await db.Rides
            .Include(r => r.Passengers)
            .FirstOrDefaultAsync(r => r.Id == rideId, ct)
            ?? throw new KeyNotFoundException("Yolculuk bulunamadı.");

        var isPassenger = ride.Passengers.Any(p => p.UserId == userId);
        var isDriver = ride.DriverId.HasValue &&
            await db.Drivers.AnyAsync(d => d.Id == ride.DriverId && d.UserId == userId, ct);

        if (!isPassenger && !isDriver)
            throw new UnauthorizedAccessException("Bu yolculuğu iptal etme yetkiniz yok.");

        if (ride.Status is RideStatus.Completed or RideStatus.Cancelled)
            throw new InvalidOperationException("Bu yolculuk zaten sonlanmış.");

        ride.Status = RideStatus.Cancelled;
        ride.CancelledAt = DateTimeOffset.UtcNow;
        ride.CancellationReason = reason;
        ride.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);

        var affectedUserIds = ride.Passengers.Select(p => p.UserId).ToList();
        if (ride.DriverId.HasValue)
        {
            var driverUser = await db.Drivers
                .Where(d => d.Id == ride.DriverId)
                .Select(d => d.UserId)
                .FirstOrDefaultAsync(ct);
            if (driverUser != Guid.Empty) affectedUserIds.Add(driverUser);
        }

        affectedUserIds.Remove(userId);

        await notificationService.SendToMultipleUsersAsync(affectedUserIds,
            "Yolculuk İptal Edildi",
            $"Yolculuk iptal edildi: {reason}",
            new Dictionary<string, string> { ["screen"] = "home" },
            ct);

        await hubContext.Clients.Group($"ride:{rideId}").SendAsync("RideCancelled", new { rideId, reason }, ct);
    }

    public async Task<RideDto> EarlyDropoffAsync(Guid passengerId, Guid rideId, EarlyDropoffRequest request, CancellationToken ct = default)
    {
        var passenger = await db.RidePassengers
            .Include(p => p.Ride).ThenInclude(r => r.Driver)
            .FirstOrDefaultAsync(p => p.RideId == rideId && p.UserId == passengerId, ct)
            ?? throw new KeyNotFoundException("Yolculuk kaydı bulunamadı.");

        if (passenger.Status != PassengerStatus.PickedUp)
            throw new InvalidOperationException("Yolcu araçta değil.");

        var rule = await db.PricingRules
            .Where(r => r.IsActive)
            .OrderByDescending(r => r.ValidFrom)
            .FirstOrDefaultAsync(ct);

        if (rule is not null)
        {
            var travelledKm = HaversineKm(
                passenger.PickupLocation.Y, passenger.PickupLocation.X,
                request.CurrentLat, request.CurrentLng);

            var newFare = fareService.CalculateEarlyDropoffFare(
                rule.PerKmRate, rule.PerMinuteRate,
                (decimal)travelledKm, (int)(travelledKm / 30.0 * 60),
                passenger.Ride.SurgeMultiplier);

            passenger.FinalFare = newFare;
            passenger.DropoffAddress = request.CurrentAddress;
            passenger.DropoffLocation = new Point(request.CurrentLng, request.CurrentLat) { SRID = 4326 };
        }

        passenger.Status = PassengerStatus.DroppedOff;
        passenger.DroppedOffAt = DateTimeOffset.UtcNow;
        passenger.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        await hubContext.Clients.Group($"ride:{rideId}").SendAsync("PassengerDroppedOff", new
        {
            rideId,
            passengerId,
            finalFare = passenger.FinalFare
        }, ct);

        return await GetRideDtoAsync(rideId, ct);
    }

    public async Task<IEnumerable<RideHistoryDto>> GetPassengerHistoryAsync(Guid userId, int page, int pageSize, CancellationToken ct = default)
    {
        var history = await db.RidePassengers
            .Include(rp => rp.Ride).ThenInclude(r => r.Driver!).ThenInclude(d => d.User)
            .Where(rp => rp.UserId == userId)
            .OrderByDescending(rp => rp.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return history.Select(rp => new RideHistoryDto(
            rp.RideId,
            rp.Ride.RideType,
            rp.Ride.Status,
            rp.PickupAddress,
            rp.DropoffAddress,
            rp.FinalFare,
            rp.Ride.Driver?.User.FullName,
            rp.CreatedAt,
            rp.Ride.CompletedAt));
    }

    public async Task<IEnumerable<RideHistoryDto>> GetDriverHistoryAsync(Guid driverId, int page, int pageSize, CancellationToken ct = default)
    {
        var history = await db.Rides
            .Where(r => r.DriverId == driverId)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return history.Select(r => new RideHistoryDto(
            r.Id, r.RideType, r.Status,
            r.OriginAddress, r.DestinationAddress,
            r.Passengers.Sum(p => p.FinalFare),
            null,
            r.CreatedAt, r.CompletedAt));
    }

    private async Task MatchNearestDriverAsync(Ride ride, double lat, double lng, string city, CancellationToken ct)
    {
        var nearby = (await locationService.GetNearbyDriversAsync(lat, lng, 5.0, city, ct)).FirstOrDefault();
        if (nearby is null)
        {
            logger.LogInformation("Uygun şoför bulunamadı. RideId: {RideId}", ride.Id);
            return;
        }

        await notificationService.SendToUserAsync(nearby.UserId,
            "Yeni Yolculuk Talebi",
            "Yakınınızda yeni bir yolculuk talebi var!",
            new Dictionary<string, string> { ["screen"] = "ride_request", ["rideId"] = ride.Id.ToString() },
            ct);

        await hubContext.Clients.Group($"driver:{nearby.DriverId}").SendAsync("NewRideRequest", new
        {
            rideId = ride.Id,
            origin = ride.OriginAddress,
            destination = ride.DestinationAddress,
            fare = ride.BaseFare
        }, ct);
    }

    private static RideDto MapToDto(Ride ride) => new(
        ride.Id,
        ride.DriverId,
        ride.Driver?.User.FullName,
        ride.Driver?.User.ProfilePhoto,
        ride.Driver?.AvgRating,
        ride.Vehicle is null ? null : new VehicleInfoDto(
            ride.Vehicle.Plate, ride.Vehicle.Brand, ride.Vehicle.Model,
            ride.Vehicle.Color, ride.Vehicle.PhotoUrl),
        ride.RideType,
        ride.Status,
        ride.MaxPassengers,
        ride.CurrentPassengers,
        ride.OriginAddress,
        ride.DestinationAddress,
        ride.OriginLocation.Y,
        ride.OriginLocation.X,
        ride.DestinationLocation.Y,
        ride.DestinationLocation.X,
        ride.TotalDistanceKm,
        ride.TotalDurationMin,
        ride.BaseFare,
        ride.SurgeMultiplier,
        ride.StartedAt,
        ride.CompletedAt,
        ride.CreatedAt,
        ride.Passengers.Select(p => new PassengerInfoDto(
            p.Id, p.UserId, p.User.FullName, p.User.ProfilePhoto,
            p.Status, p.PickupAddress, p.DropoffAddress, p.FinalFare)));

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLon = (lon2 - lon1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
