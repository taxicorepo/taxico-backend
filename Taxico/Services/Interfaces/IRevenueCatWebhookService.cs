using Taxico.DTOs.Webhooks;

namespace Taxico.Services.Interfaces;

public interface IRevenueCatWebhookService
{
    Task HandleEventAsync(RevenueCatWebhookPayload payload, CancellationToken ct = default);
}
