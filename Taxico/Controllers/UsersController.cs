using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Taxico.Common;
using Taxico.Data;
using Taxico.DTOs.Notifications;
using Taxico.DTOs.Users;
using Taxico.Entities;

namespace Taxico.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController(TaxicoDbContext db) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> GetMe(CancellationToken ct)
    {
        var userId = GetUserId();
        var user = await db.Users
            .Include(u => u.SavedAddresses)
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        return Ok(ApiResponse<UserProfileDto>.Ok(MapToDto(user)));
    }

    [HttpPut("me")]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> UpdateMe(UpdateProfileRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var user = await db.Users.FindAsync([userId], ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        if (request.FullName is not null) user.FullName = request.FullName;
        if (request.Email is not null) user.Email = request.Email;
        if (request.PreferredLanguage is not null) user.PreferredLanguage = request.PreferredLanguage;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);

        return Ok(ApiResponse<UserProfileDto>.Ok(MapToDto(user)));
    }

    [HttpPut("me/profile-photo")]
    public async Task<ActionResult<ApiResponse>> UpdateProfilePhoto([FromBody] string photoUrl, CancellationToken ct)
    {
        var userId = GetUserId();
        var user = await db.Users.FindAsync([userId], ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        user.ProfilePhoto = photoUrl;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return Ok(ApiResponse.Ok("Profil fotoğrafı güncellendi."));
    }

    [HttpGet("me/addresses")]
    public async Task<ActionResult<ApiResponse<IEnumerable<SavedAddressDto>>>> GetAddresses(CancellationToken ct)
    {
        var userId = GetUserId();
        var addresses = await db.SavedAddresses
            .Where(a => a.UserId == userId)
            .ToListAsync(ct);

        return Ok(ApiResponse<IEnumerable<SavedAddressDto>>.Ok(
            addresses.Select(a => new SavedAddressDto(a.Id, a.Label, a.Title,
                a.Location.Y, a.Location.X, a.IsDefault))));
    }

    [HttpPost("me/addresses")]
    public async Task<ActionResult<ApiResponse<SavedAddressDto>>> AddAddress(SavedAddressRequest request, CancellationToken ct)
    {
        var userId = GetUserId();

        if (request.IsDefault)
        {
            var existing = await db.SavedAddresses
                .Where(a => a.UserId == userId && a.IsDefault)
                .ToListAsync(ct);
            existing.ForEach(a => a.IsDefault = false);
        }

        var address = new SavedAddress
        {
            UserId = userId,
            Label = request.Label,
            Title = request.Title,
            Location = new Point(request.Longitude, request.Latitude) { SRID = 4326 },
            IsDefault = request.IsDefault
        };

        db.SavedAddresses.Add(address);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetAddresses), null,
            ApiResponse<SavedAddressDto>.Ok(
                new SavedAddressDto(address.Id, address.Label, address.Title,
                    address.Location.Y, address.Location.X, address.IsDefault)));
    }

    [HttpDelete("me/addresses/{id}")]
    public async Task<ActionResult<ApiResponse>> DeleteAddress(Guid id, CancellationToken ct)
    {
        var userId = GetUserId();
        var address = await db.SavedAddresses
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, ct)
            ?? throw new KeyNotFoundException("Adres bulunamadı.");

        db.SavedAddresses.Remove(address);
        await db.SaveChangesAsync(ct);

        return Ok(ApiResponse.Ok("Adres silindi."));
    }

    [HttpPost("me/device-token")]
    public async Task<ActionResult<ApiResponse>> RegisterDeviceToken(RegisterDeviceTokenRequest request, CancellationToken ct)
    {
        var userId = GetUserId();

        var existing = await db.DeviceTokens
            .FirstOrDefaultAsync(dt => dt.PlayerId == request.PlayerId, ct);

        if (existing is not null)
        {
            existing.UserId = userId;
            existing.IsActive = true;
            existing.LastUsedAt = DateTimeOffset.UtcNow;
        }
        else
        {
            db.DeviceTokens.Add(new DeviceToken
            {
                UserId = userId,
                PlayerId = request.PlayerId,
                Platform = request.Platform,
                DeviceModel = request.DeviceModel,
                OsVersion = request.OsVersion,
                AppVersion = request.AppVersion,
                IsActive = true,
                LastUsedAt = DateTimeOffset.UtcNow
            });
        }

        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse.Ok("Device token kaydedildi."));
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")!);

    private static UserProfileDto MapToDto(User u) => new(
        u.Id, u.Phone, u.FullName, u.Email, u.ProfilePhoto,
        u.Roles.Select(r => r.Role.ToString()).ToList(),
        u.PhoneVerified, u.IsActive, u.PreferredLanguage,
        u.LastSeenAt, u.CreatedAt,
        u.SavedAddresses.Select(a => new SavedAddressDto(
            a.Id, a.Label, a.Title, a.Location.Y, a.Location.X, a.IsDefault)));
}
