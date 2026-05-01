using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taxico.Common;
using Taxico.Data;
using Taxico.DTOs.Admin;
using Taxico.Enums;
using Taxico.Services.Interfaces;

namespace Taxico.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController(
    TaxicoDbContext db,
    INotificationService notificationService) : ControllerBase
{
    // ─── Users ──────────────────────────────────────────────────────────────

    [HttpGet("users")]
    public async Task<ActionResult<ApiResponse<PagedResult<object>>>> GetUsers(
        [FromQuery] AdminUserFilterRequest filter, CancellationToken ct)
    {
        var query = db.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search)) 
            query = query.Where(u =>
                u.FullName.Contains(filter.Search) ||
                u.Phone.Contains(filter.Search) ||
                (u.Email != null && u.Email.Contains(filter.Search)));

        if (filter.Role.HasValue)
            query = query.Where(u => u.Roles.Any(r => r.Role == filter.Role.Value));

        if (filter.IsBanned.HasValue)
            query = query.Where(u => u.IsBanned == filter.IsBanned.Value);

        var total = await query.CountAsync(ct);
        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(u => (object)new
            {
                u.Id, u.Phone, u.FullName, u.Email,
                Roles = u.Roles.Select(r => r.Role.ToString()).ToList(),
                u.IsActive, u.IsBanned, u.BanReason, u.CreatedAt, u.LastSeenAt
            })
            .ToListAsync(ct);

        return Ok(ApiResponse<PagedResult<object>>.Ok(new PagedResult<object>
        {
            Items = users,
            TotalCount = total,
            Page = filter.Page,
            PageSize = filter.PageSize
        }));
    }

    [HttpPost("users/{id}/ban")]
    public async Task<ActionResult<ApiResponse>> BanUser(Guid id, BanUserRequest request, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        user.IsBanned = true;
        user.BanReason = request.Reason;
        user.IsActive = false;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        await notificationService.SendToUserAsync(id,
            "Hesabınız Askıya Alındı",
            $"Hesabınız askıya alındı: {request.Reason}", null, ct);

        return Ok(ApiResponse.Ok("Kullanıcı yasaklandı."));
    }

    [HttpPost("users/{id}/unban")]
    public async Task<ActionResult<ApiResponse>> UnbanUser(Guid id, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        user.IsBanned = false;
        user.BanReason = null;
        user.IsActive = true;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return Ok(ApiResponse.Ok("Kullanıcı yasağı kaldırıldı."));
    }

    // ─── Drivers ────────────────────────────────────────────────────────────

    [HttpGet("drivers/pending")]
    public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> GetPendingDrivers(CancellationToken ct)
    {
        var drivers = await db.Drivers
            .Include(d => d.User)
            .Include(d => d.Documents)
            .Where(d => !d.IsApproved)
            .Select(d => (object)new
            {
                d.Id, d.UserId,
                FullName = d.User.FullName,
                Phone = d.User.Phone,
                d.LicenseNumber, d.LicenseExpiry, d.City, d.CreatedAt,
                Documents = d.Documents.Select(doc => new
                {
                    doc.Id, doc.DocType, doc.FileUrl, doc.Status, doc.ExpiryDate
                })
            })
            .ToListAsync(ct);

        return Ok(ApiResponse<IEnumerable<object>>.Ok(drivers));
    }

    [HttpPost("drivers/{id}/approve")]
    public async Task<ActionResult<ApiResponse>> ApproveDriver(Guid id, CancellationToken ct)
    {
        var driver = await db.Drivers
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new KeyNotFoundException("Şoför bulunamadı.");

        driver.IsApproved = true;
        driver.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        await notificationService.SendToUserAsync(driver.UserId,
            "Şoför Hesabınız Onaylandı",
            "Tebrikler! Şoför hesabınız onaylandı. Artık yolculuk kabul edebilirsiniz.",
            new Dictionary<string, string> { ["screen"] = "driver_home" }, ct);

        return Ok(ApiResponse.Ok("Şoför onaylandı."));
    }

    [HttpPost("drivers/{id}/reject")]
    public async Task<ActionResult<ApiResponse>> RejectDriver(Guid id, [FromBody] string reason, CancellationToken ct)
    {
        var driver = await db.Drivers
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new KeyNotFoundException("Şoför bulunamadı.");

        await notificationService.SendToUserAsync(driver.UserId,
            "Şoför Başvurusu Reddedildi",
            $"Şoför başvurunuz reddedildi: {reason}", null, ct);

        return Ok(ApiResponse.Ok("Red bildirimi gönderildi."));
    }

    // ─── Documents ──────────────────────────────────────────────────────────

    [HttpPost("documents/{id}/review")]
    public async Task<ActionResult<ApiResponse>> ReviewDocument(
        Guid id, ReviewDocumentRequest request, CancellationToken ct)
    {
        var adminId = Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!);

        var doc = await db.DriverDocuments
            .Include(d => d.Driver)
            .FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new KeyNotFoundException("Belge bulunamadı.");

        doc.Status = request.Status;
        doc.RejectionNote = request.RejectionNote;
        doc.ReviewedBy = adminId;
        doc.ReviewedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return Ok(ApiResponse.Ok("Belge incelendi."));
    }

    // ─── Complaints ─────────────────────────────────────────────────────────

    [HttpGet("complaints")]
    public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> GetComplaints(
        [FromQuery] string? status = "OPEN", CancellationToken ct = default)
    {
        var query = db.Complaints.Include(c => c.Reporter).AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(c => c.Status == status);

        var complaints = await query
            .OrderByDescending(c => c.IsEmergency)
            .ThenByDescending(c => c.CreatedAt)
            .Select(c => (object)new
            {
                c.Id, c.Type, c.Description, c.IsEmergency, c.Status,
                ReporterName = c.Reporter.FullName, c.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(ApiResponse<IEnumerable<object>>.Ok(complaints));
    }

    [HttpPost("complaints/{id}/resolve")]
    public async Task<ActionResult<ApiResponse>> ResolveComplaint(
        Guid id, ResolveComplaintRequest request, CancellationToken ct)
    {
        var adminId = Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!);
        var complaint = await db.Complaints.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Şikayet bulunamadı.");

        complaint.Status = "RESOLVED";
        complaint.Resolution = request.Resolution;
        complaint.ResolvedBy = adminId;
        complaint.ResolvedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return Ok(ApiResponse.Ok("Şikayet çözüldü."));
    }

    // ─── Rides (live map) ────────────────────────────────────────────────────

    [HttpGet("rides/active")]
    public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> GetActiveRides(CancellationToken ct)
    {
        var rides = await db.Rides
            .Include(r => r.Driver).ThenInclude(d => d!.User)
            .Include(r => r.Passengers)
            .Where(r => r.Status == RideStatus.InProgress || r.Status == RideStatus.DriverAssigned)
            .Select(r => (object)new
            {
                r.Id, r.RideType, r.Status,
                DriverName = r.Driver != null ? r.Driver.User.FullName : null,
                DriverLat = r.Driver != null && r.Driver.CurrentLocation != null
                    ? r.Driver.CurrentLocation.Y : (double?)null,
                DriverLng = r.Driver != null && r.Driver.CurrentLocation != null
                    ? r.Driver.CurrentLocation.X : (double?)null,
                OriginLat = r.OriginLocation.Y,
                OriginLng = r.OriginLocation.X,
                DestLat = r.DestinationLocation.Y,
                DestLng = r.DestinationLocation.X,
                PassengerCount = r.Passengers.Count,
                r.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(ApiResponse<IEnumerable<object>>.Ok(rides));
    }

    // ─── Reports ─────────────────────────────────────────────────────────────

    [HttpGet("reports/summary")]
    public async Task<ActionResult<ApiResponse<object>>> GetSummary(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        var start = from.HasValue ? new DateTimeOffset(from.Value) : DateTimeOffset.UtcNow.AddDays(-30);
        var end = to.HasValue ? new DateTimeOffset(to.Value) : DateTimeOffset.UtcNow;

        var totalRides = await db.Rides.CountAsync(r => r.CreatedAt >= start && r.CreatedAt <= end, ct);
        var completedRides = await db.Rides.CountAsync(r => r.Status == RideStatus.Completed && r.CompletedAt >= start && r.CompletedAt <= end, ct);
        var cancelledRides = await db.Rides.CountAsync(r => r.Status == RideStatus.Cancelled && r.CancelledAt >= start && r.CancelledAt <= end, ct);
        var totalRevenue = await db.Transactions
            .Where(t => t.Status == TransactionStatus.Completed && t.PaidAt >= start && t.PaidAt <= end)
            .SumAsync(t => t.Amount, ct);
        var activeUsers = await db.Users.CountAsync(u => u.LastSeenAt >= start, ct);
        var newUsers = await db.Users.CountAsync(u => u.CreatedAt >= start && u.CreatedAt <= end, ct);
        var activeDrivers = await db.Drivers.CountAsync(d => d.IsApproved && d.IsOnline, ct);
        var openComplaints = await db.Complaints.CountAsync(c => c.Status == "OPEN", ct);

        return Ok(ApiResponse<object>.Ok(new
        {
            Period = new { From = start, To = end },
            totalRides, completedRides, cancelledRides, totalRevenue,
            activeUsers, newUsers, activeDrivers, openComplaints
        }));
    }
}
