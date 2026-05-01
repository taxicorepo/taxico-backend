using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taxico.Common;
using Taxico.Data;
using Taxico.DTOs.Ratings;
using Taxico.Entities;

namespace Taxico.Controllers;

[ApiController]
[Route("api/ratings")]
[Authorize]
public class RatingsController(TaxicoDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse>> CreateRating(CreateRatingRequest request, CancellationToken ct)
    {
        var userId = GetUserId();

        var rideExists = await db.Rides
            .AnyAsync(r => r.Id == request.RideId && r.Passengers.Any(p => p.UserId == userId), ct);
        if (!rideExists)
            throw new UnauthorizedAccessException("Bu yolculuk için değerlendirme yapma yetkiniz yok.");

        if (request.Score < 1 || request.Score > 5)
            throw new ArgumentException("Puan 1-5 arasında olmalıdır.");

        var alreadyRated = await db.Ratings.AnyAsync(
            r => r.RideId == request.RideId && r.FromUserId == userId, ct);
        if (alreadyRated)
            throw new InvalidOperationException("Bu yolculuk için zaten değerlendirme yaptınız.");

        var rating = new Rating
        {
            RideId = request.RideId,
            FromUserId = userId,
            ToUserId = request.ToUserId,
            Score = request.Score,
            Comment = request.Comment,
            Tags = request.Tags,
            IsVisible = true
        };

        db.Ratings.Add(rating);
        await db.SaveChangesAsync(ct);

        await UpdateUserAvgRatingAsync(request.ToUserId, ct);

        return Ok(ApiResponse.Ok("Değerlendirme kaydedildi."));
    }

    [HttpGet("user/{userId}")]
    public async Task<ActionResult<ApiResponse<object>>> GetUserRatings(
        Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var ratings = await db.Ratings
            .Include(r => r.FromUser)
            .Where(r => r.ToUserId == userId && r.IsVisible)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new
            {
                r.Id,
                r.Score,
                r.Comment,
                r.Tags,
                FromUserName = r.FromUser.FullName,
                FromUserPhoto = r.FromUser.ProfilePhoto,
                r.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(ApiResponse<object>.Ok(ratings));
    }

    private async Task UpdateUserAvgRatingAsync(Guid userId, CancellationToken ct)
    {
        var avg = await db.Ratings
            .Where(r => r.ToUserId == userId && r.IsVisible)
            .AverageAsync(r => (double?)r.Score, ct);

        if (avg is null) return;

        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.UserId == userId, ct);
        if (driver is not null)
        {
            driver.AvgRating = Math.Round((decimal)avg, 2);
            driver.UpdatedAt = DateTimeOffset.UtcNow;

            if (driver.AvgRating < 3.5m)
            {
                // Low rating auto-warning: handled via admin notification or dashboard
            }

            await db.SaveChangesAsync(ct);
        }
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")!);
}
