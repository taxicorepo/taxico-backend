using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Taxico.Common;
using Taxico.Data;
using Taxico.DTOs.Drivers;
using Taxico.Entities;
using Taxico.Enums;
using Taxico.Services.Interfaces;

namespace Taxico.Controllers;

[ApiController]
[Route("api/drivers")]
[Authorize]
public class DriversController(
    TaxicoDbContext db,
    IDriverLocationService locationService,
    INotificationService notificationService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<DriverDto>>> Register(RegisterDriverRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var user = await db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        if (await db.Drivers.AnyAsync(d => d.UserId == userId, ct))
            throw new InvalidOperationException("Bu kullanıcı zaten şoför olarak kayıtlı.");

        if (await db.Drivers.AnyAsync(d => d.LicenseNumber == request.LicenseNumber, ct))
            throw new InvalidOperationException("Bu ehliyet numarası zaten kayıtlı.");

        var driver = new Driver
        {
            UserId = userId,
            LicenseNumber = request.LicenseNumber,
            LicenseExpiry = request.LicenseExpiry,
            City = request.City,
            IsApproved = false,
            IsOnline = false
        };

        if (!user.Roles.Any(r => r.Role == UserRole.Driver))
            db.Set<UserRoleEntry>().Add(new UserRoleEntry { UserId = user.Id, Role = UserRole.Driver });
        user.UpdatedAt = DateTimeOffset.UtcNow;

        db.Drivers.Add(driver);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetMe), null, ApiResponse<DriverDto>.Ok(MapToDto(driver, user)));
    }

    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<DriverDto>>> GetMe(CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await db.Drivers
            .Include(d => d.User)
            .Include(d => d.Vehicles)
            .Include(d => d.Documents)
            .FirstOrDefaultAsync(d => d.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Şoför kaydı bulunamadı.");

        return Ok(ApiResponse<DriverDto>.Ok(MapToDto(driver, driver.User)));
    }

    [HttpPost("me/location")]
    public async Task<ActionResult<ApiResponse>> UpdateLocation(UpdateDriverLocationRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Şoför kaydı bulunamadı.");

        if (!driver.IsApproved)
            throw new InvalidOperationException("Şoför onaylanmamış.");

        await locationService.UpdateLocationAsync(driver.Id, request.Latitude, request.Longitude, ct);
        return Ok(ApiResponse.Ok("Konum güncellendi."));
    }

    [HttpPost("me/online")]
    public async Task<ActionResult<ApiResponse>> ToggleOnline(ToggleOnlineRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Şoför kaydı bulunamadı.");

        if (!driver.IsApproved)
            throw new InvalidOperationException("Şoför onaylanmamış.");

        driver.IsOnline = request.IsOnline;
        driver.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        if (!request.IsOnline)
            await locationService.RemoveLocationAsync(driver.Id, ct);

        return Ok(ApiResponse.Ok(request.IsOnline ? "Çevrimiçi oldunuz." : "Çevrimdışı oldunuz."));
    }

    [HttpPost("me/vehicles")]
    public async Task<ActionResult<ApiResponse<VehicleDto>>> AddVehicle(RegisterVehicleRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Şoför kaydı bulunamadı.");

        if (await db.Vehicles.AnyAsync(v => v.Plate == request.Plate, ct))
            throw new InvalidOperationException("Bu plaka zaten kayıtlı.");

        var vehicle = new Vehicle
        {
            DriverId = driver.Id,
            Plate = request.Plate,
            Brand = request.Brand,
            Model = request.Model,
            Year = request.Year,
            Color = request.Color,
            PassengerCapacity = request.PassengerCapacity,
            PhotoUrl = request.PhotoUrl,
            IsActive = true
        };

        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetMe), null, ApiResponse<VehicleDto>.Ok(
            new VehicleDto(vehicle.Id, vehicle.Plate, vehicle.Brand, vehicle.Model,
                vehicle.Year, vehicle.Color, vehicle.PassengerCapacity, vehicle.IsActive, vehicle.PhotoUrl)));
    }

    [HttpPost("me/documents")]
    public async Task<ActionResult<ApiResponse<DriverDocumentDto>>> UploadDocument(UploadDocumentRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Şoför kaydı bulunamadı.");

        var doc = new DriverDocument
        {
            DriverId = driver.Id,
            DocType = request.DocType,
            FileUrl = request.FileUrl,
            ExpiryDate = request.ExpiryDate,
            Status = DocumentStatus.Pending
        };

        db.DriverDocuments.Add(doc);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetMe), null, ApiResponse<DriverDocumentDto>.Ok(
            new DriverDocumentDto(doc.Id, doc.DocType, doc.FileUrl, doc.Status, doc.ExpiryDate, null, doc.CreatedAt)));
    }

    [HttpGet("me/documents")]
    public async Task<ActionResult<ApiResponse<IEnumerable<DriverDocumentDto>>>> GetDocuments(CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Şoför kaydı bulunamadı.");

        var docs = await db.DriverDocuments
            .Where(d => d.DriverId == driver.Id)
            .ToListAsync(ct);

        return Ok(ApiResponse<IEnumerable<DriverDocumentDto>>.Ok(
            docs.Select(d => new DriverDocumentDto(
                d.Id, d.DocType, d.FileUrl, d.Status, d.ExpiryDate, d.RejectionNote, d.CreatedAt))));
    }

    [HttpGet("me/earnings")]
    public async Task<ActionResult<ApiResponse<DriverEarningsDto>>> GetEarnings(CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Şoför kaydı bulunamadı.");

        var now = DateTimeOffset.UtcNow;
        var todayStart = now.Date;
        var weekStart = todayStart.AddDays(-(int)now.DayOfWeek);
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);

        var completedRides = await db.Rides
            .Include(r => r.Passengers)
            .Where(r => r.DriverId == driver.Id && r.Status == RideStatus.Completed)
            .ToListAsync(ct);

        decimal TotalFare(IEnumerable<Entities.Ride> rides) =>
            rides.SelectMany(r => r.Passengers).Sum(p => p.FinalFare);

        var todayRides = completedRides.Where(r => r.CompletedAt >= todayStart).ToList();
        var weekRides = completedRides.Where(r => r.CompletedAt >= weekStart).ToList();
        var monthRides = completedRides.Where(r => r.CompletedAt >= monthStart).ToList();

        return Ok(ApiResponse<DriverEarningsDto>.Ok(new DriverEarningsDto(
            TotalFare(todayRides), TotalFare(weekRides), TotalFare(monthRides),
            todayRides.Count, weekRides.Count, monthRides.Count)));
    }

    [HttpGet("nearby")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IEnumerable<NearbyDriverDto>>>> GetNearby(
        [FromQuery] double lat, [FromQuery] double lng,
        [FromQuery] string city, [FromQuery] double radiusKm = 5,
        CancellationToken ct = default)
    {
        var drivers = await locationService.GetNearbyDriversAsync(lat, lng, radiusKm, city, ct);
        return Ok(ApiResponse<IEnumerable<NearbyDriverDto>>.Ok(drivers));
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")!);

    private static DriverDto MapToDto(Driver d, Entities.User u) => new(
        d.Id, d.UserId, u.FullName, u.ProfilePhoto, d.LicenseNumber, d.LicenseExpiry,
        d.IsApproved, d.IsOnline, d.AvgRating, d.TotalRides, d.TotalEarnings, d.AcceptanceRate, d.City,
        d.CurrentLocation is null ? null : new DriverLocationDto(d.CurrentLocation.Y, d.CurrentLocation.X, d.LocationUpdatedAt),
        d.Vehicles.Select(v => new VehicleDto(v.Id, v.Plate, v.Brand, v.Model, v.Year, v.Color, v.PassengerCapacity, v.IsActive, v.PhotoUrl)));
}
