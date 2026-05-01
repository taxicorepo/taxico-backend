using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taxico.Common;
using Taxico.Data;
using Taxico.DTOs.Admin;
using Taxico.Entities;
using Taxico.Enums;

namespace Taxico.Controllers;

[ApiController]
[Route("api/pricing")]
public class PricingController(TaxicoDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<object>>>> GetRules(
        [FromQuery] string? city, [FromQuery] bool? activeOnly = true, CancellationToken ct = default)
    {
        var query = db.PricingRules.AsQueryable();
        if (!string.IsNullOrEmpty(city)) query = query.Where(r => r.City == city);
        if (activeOnly == true) query = query.Where(r => r.IsActive);

        var rules = await query
            .OrderBy(r => r.City).ThenBy(r => r.RideType)
            .Select(r => (object)new
            {
                r.Id, r.City, r.RideType, r.BaseFare, r.PerKmRate, r.PerMinuteRate,
                r.SurgeStartHour, r.SurgeEndHour, r.SurgeMultiplier,
                r.IsActive, r.ValidFrom, r.ValidUntil
            })
            .ToListAsync(ct);

        return Ok(ApiResponse<IEnumerable<object>>.Ok(rules));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse<object>>> CreateRule(
        CreatePricingRuleRequest request, CancellationToken ct)
    {
        var rule = new PricingRule
        {
            City = request.City,
            RideType = request.RideType,
            BaseFare = request.BaseFare,
            PerKmRate = request.PerKmRate,
            PerMinuteRate = request.PerMinuteRate,
            SurgeStartHour = request.SurgeStartHour,
            SurgeEndHour = request.SurgeEndHour,
            SurgeMultiplier = request.SurgeMultiplier,
            IsActive = true,
            ValidFrom = request.ValidFrom,
            ValidUntil = request.ValidUntil
        };

        db.PricingRules.Add(rule);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetRules), ApiResponse<object>.Ok(new { rule.Id }));
    }

    [HttpPut("{id}/deactivate")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ApiResponse>> Deactivate(Guid id, CancellationToken ct)
    {
        var rule = await db.PricingRules.FindAsync([id], ct)
            ?? throw new KeyNotFoundException("Kural bulunamadı.");

        rule.IsActive = false;
        await db.SaveChangesAsync(ct);

        return Ok(ApiResponse.Ok("Kural devre dışı bırakıldı."));
    }
}
