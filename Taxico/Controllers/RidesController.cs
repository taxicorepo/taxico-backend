using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Taxico.Common;
using Taxico.DTOs.Rides;
using Taxico.Services;
using Taxico.Services.Interfaces;

namespace Taxico.Controllers;

[ApiController]
[Route("api/rides")]
[Authorize]
public class RidesController(RideService rideService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse<RideDto>>> CreateRide(CreateRideRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var ride = await rideService.CreateRideAsync(userId, request, ct);
        return CreatedAtAction(nameof(GetRide), new { id = ride.Id }, ApiResponse<RideDto>.Ok(ride));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<RideDto>>> GetRide(Guid id, CancellationToken ct)
    {
        var ride = await rideService.GetRideDtoAsync(id, ct);
        return Ok(ApiResponse<RideDto>.Ok(ride));
    }

    [HttpPost("{id}/accept")]
    public async Task<ActionResult<ApiResponse>> AcceptRide(Guid id, CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await GetDriverIdAsync(userId, ct);
        await rideService.AcceptRideAsync(driver, id, ct);
        return Ok(ApiResponse.Ok("Yolculuk kabul edildi."));
    }

    [HttpPost("{id}/arrived")]
    public async Task<ActionResult<ApiResponse>> DriverArrived(Guid id, CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await GetDriverIdAsync(userId, ct);
        await rideService.DriverArrivedAsync(driver, id, ct);
        return Ok(ApiResponse.Ok("Varış bildirildi."));
    }

    [HttpPost("{id}/start")]
    public async Task<ActionResult<ApiResponse>> StartRide(Guid id, CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await GetDriverIdAsync(userId, ct);
        await rideService.StartRideAsync(driver, id, ct);
        return Ok(ApiResponse.Ok("Yolculuk başlatıldı."));
    }

    [HttpPost("{id}/complete")]
    public async Task<ActionResult<ApiResponse>> CompleteRide(Guid id, CancellationToken ct)
    {
        var userId = GetUserId();
        var driver = await GetDriverIdAsync(userId, ct);
        await rideService.CompleteRideAsync(driver, id, ct);
        return Ok(ApiResponse.Ok("Yolculuk tamamlandı."));
    }

    [HttpPost("{id}/cancel")]
    public async Task<ActionResult<ApiResponse>> CancelRide(Guid id, CancelRideRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        await rideService.CancelRideAsync(userId, id, request.Reason, ct);
        return Ok(ApiResponse.Ok("Yolculuk iptal edildi."));
    }

    [HttpPost("{id}/early-dropoff")]
    public async Task<ActionResult<ApiResponse<RideDto>>> EarlyDropoff(Guid id, EarlyDropoffRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var ride = await rideService.EarlyDropoffAsync(userId, id, request, ct);
        return Ok(ApiResponse<RideDto>.Ok(ride));
    }

    [HttpGet("history")]
    public async Task<ActionResult<ApiResponse<IEnumerable<RideHistoryDto>>>> GetHistory(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var userId = GetUserId();
        var history = await rideService.GetPassengerHistoryAsync(userId, page, pageSize, ct);
        return Ok(ApiResponse<IEnumerable<RideHistoryDto>>.Ok(history));
    }

    [HttpGet("fare-estimate")]
    public async Task<ActionResult<ApiResponse<FareEstimateDto>>> GetFareEstimate(
        [FromQuery] double originLat, [FromQuery] double originLng,
        [FromQuery] double destLat, [FromQuery] double destLng,
        [FromQuery] string rideType = "Solo", [FromQuery] string city = "Istanbul",
        CancellationToken ct = default)
    {
        if (!Enum.TryParse<Taxico.Enums.RideType>(rideType, true, out var rt))
            return BadRequest(ApiResponse<FareEstimateDto>.Fail("Geçersiz yolculuk tipi."));

        var fareService = HttpContext.RequestServices.GetRequiredService<IFareCalculationService>();
        var estimate = await fareService.EstimateFareAsync(originLat, originLng, destLat, destLng, rt, city, ct);
        return Ok(ApiResponse<FareEstimateDto>.Ok(estimate));
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")!);

    private async Task<Guid> GetDriverIdAsync(Guid userId, CancellationToken ct)
    {
        var db = HttpContext.RequestServices.GetRequiredService<Taxico.Data.TaxicoDbContext>();
        return await db.FindDriverIdByUserAsync(userId, ct);
    }
}
