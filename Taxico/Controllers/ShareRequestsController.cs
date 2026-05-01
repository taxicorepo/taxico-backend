using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxico.Common;
using Taxico.DTOs.ShareRequests;
using Taxico.Services;

namespace Taxico.Controllers;

[ApiController]
[Route("api/share-requests")]
[Authorize]
public class ShareRequestsController(ShareRequestService shareRequestService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ShareRequestDto>>> CreateShareRequest(
        [FromBody] CreateShareRequestBody body, CancellationToken ct)
    {
        var userId = GetUserId();
        var result = await shareRequestService.CreateShareRequestAsync(
            userId, body.RideId,
            body.PickupLat, body.PickupLng,
            body.DropoffLat, body.DropoffLng,
            body.PickupAddress, body.DropoffAddress, ct);
        return CreatedAtAction(nameof(CreateShareRequest), ApiResponse<ShareRequestDto>.Ok(result));
    }

    [HttpPost("{id}/respond")]
    public async Task<ActionResult<ApiResponse<ShareRequestDto>>> Respond(
        Guid id, RespondShareRequestRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var result = await shareRequestService.RespondToShareRequestAsync(
            userId, id, request.Accept, request.RejectionReason, ct);
        return Ok(ApiResponse<ShareRequestDto>.Ok(result));
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")!);
}

public record CreateShareRequestBody(
    Guid RideId,
    double PickupLat,
    double PickupLng,
    double DropoffLat,
    double DropoffLng,
    string PickupAddress,
    string DropoffAddress);
