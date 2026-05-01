using Microsoft.AspNetCore.Mvc;
using Taxico.Common;
using Taxico.DTOs.Webhooks;
using Taxico.Services.Interfaces;

namespace Taxico.Controllers;

[ApiController]
[Route("api/webhooks")]
public class WebhooksController(
    IRevenueCatWebhookService webhookService,
    IConfiguration configuration,
    ILogger<WebhooksController> logger) : ControllerBase
{
    [HttpPost("revenuecat")]
    public async Task<ActionResult<ApiResponse>> RevenueCat(
        [FromBody] RevenueCatWebhookPayload payload,
        CancellationToken ct)
    {
        var secret = configuration["RevenueCat:WebhookSecret"];
        if (!string.IsNullOrEmpty(secret))
        {
            if (!Request.Headers.TryGetValue("Authorization", out var authHeader) ||
                authHeader.ToString() != secret)
            {
                logger.LogWarning("RevenueCat webhook yetkisiz erişim girişimi.");
                return Unauthorized(ApiResponse.Fail("Yetkisiz."));
            }
        }

        await webhookService.HandleEventAsync(payload, ct);
        return Ok(ApiResponse.Ok("Event işlendi."));
    }
}
