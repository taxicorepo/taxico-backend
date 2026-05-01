using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Taxico.Common;
using Taxico.Data;
using Taxico.DTOs.Complaints;
using Taxico.Entities;
using Taxico.Services.Interfaces;

namespace Taxico.Controllers;

[ApiController]
[Route("api/complaints")]
[Authorize]
public class ComplaintsController(TaxicoDbContext db, INotificationService notificationService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse>> CreateComplaint(CreateComplaintRequest request, CancellationToken ct)
    {
        var userId = GetUserId();

        var complaint = new Complaint
        {
            RideId = request.RideId,
            ReportedBy = userId,
            ReportedUser = request.ReportedUserId,
            Type = request.Type,
            Description = request.Description,
            IsEmergency = request.IsEmergency,
            Location = request.Latitude.HasValue && request.Longitude.HasValue
                ? new Point(request.Longitude.Value, request.Latitude.Value) { SRID = 4326 }
                : null,
            Status = "OPEN"
        };

        db.Complaints.Add(complaint);
        await db.SaveChangesAsync(ct);

        if (request.IsEmergency)
        {
            var adminIds = await db.Users
                .Where(u => u.Roles.Any(r => r.Role == Enums.UserRole.Admin))
                .Select(u => u.Id)
                .ToListAsync(ct);

            await notificationService.SendToMultipleUsersAsync(adminIds,
                "ACİL ŞİKAYET",
                $"Yeni acil şikayet: {request.Type} - {request.Description[..Math.Min(50, request.Description.Length)]}",
                new Dictionary<string, string> { ["screen"] = "complaint", ["complaintId"] = complaint.Id.ToString() },
                ct);
        }

        return Ok(ApiResponse.Ok("Şikayet kaydedildi."));
    }

    [HttpGet("mine")]
    public async Task<ActionResult<ApiResponse<object>>> GetMyComplaints(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var userId = GetUserId();
        var complaints = await db.Complaints
            .Where(c => c.ReportedBy == userId)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.Type,
                c.Description,
                c.IsEmergency,
                c.Status,
                c.Resolution,
                c.CreatedAt,
                c.ResolvedAt
            })
            .ToListAsync(ct);

        return Ok(ApiResponse<object>.Ok(complaints));
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")!);
}
