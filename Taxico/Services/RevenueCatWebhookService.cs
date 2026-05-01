using Microsoft.EntityFrameworkCore;
using Taxico.Data;
using Taxico.DTOs.Webhooks;
using Taxico.Enums;
using Taxico.Services.Interfaces;

namespace Taxico.Services;

public class RevenueCatWebhookService(
    TaxicoDbContext db,
    INotificationService notificationService,
    ILogger<RevenueCatWebhookService> logger) : IRevenueCatWebhookService
{
    public async Task HandleEventAsync(RevenueCatWebhookPayload payload, CancellationToken ct = default)
    {
        var ev = payload.Event;
        logger.LogInformation("RevenueCat event alındı: {Type} | AppUserId: {UserId} | TxnId: {TxnId}",
            ev.Type, ev.AppUserId, ev.TransactionId);

        switch (ev.Type)
        {
            case "INITIAL_PURCHASE":
            case "NON_SUBSCRIPTION_PURCHASE":
                await HandlePurchaseAsync(ev, ct);
                break;

            case "REFUND":
                await HandleRefundAsync(ev, ct);
                break;

            case "RENEWAL":
            case "PRODUCT_CHANGE":
                logger.LogInformation("RevenueCat abonelik eventi işlendi: {Type}", ev.Type);
                break;

            default:
                logger.LogDebug("İşlenmeyen RevenueCat eventi: {Type}", ev.Type);
                break;
        }
    }

    private async Task HandlePurchaseAsync(RevenueCatEvent ev, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(ev.TransactionId)) return;

        var txn = await db.Transactions
            .Include(t => t.RidePassenger)
            .FirstOrDefaultAsync(t => t.RevenuecatTransactionId == ev.TransactionId, ct);

        if (txn is not null)
        {
            logger.LogDebug("Transaction zaten işlenmiş: {TxnId}", ev.TransactionId);
            return;
        }

        if (!Guid.TryParse(ev.AppUserId, out var userId)) return;

        var latestPendingPassenger = await db.RidePassengers
            .Include(rp => rp.Ride)
            .Include(rp => rp.User)
            .Where(rp => rp.UserId == userId
                && rp.Status == PassengerStatus.DroppedOff
                && !rp.Transactions.Any(t => t.Status == TransactionStatus.Completed))
            .OrderByDescending(rp => rp.DroppedOffAt)
            .FirstOrDefaultAsync(ct);

        if (latestPendingPassenger is null)
        {
            logger.LogWarning("RevenueCat ödeme için bekleyen yolculuk bulunamadı: {UserId}", userId);
            return;
        }

        var newTxn = new Entities.Transaction
        {
            RidePassengerId = latestPendingPassenger.Id,
            RevenuecatTransactionId = ev.TransactionId,
            RevenuecatProductId = ev.ProductId,
            Amount = ev.Price ?? latestPendingPassenger.FinalFare,
            Currency = ev.Currency ?? "TRY",
            Status = TransactionStatus.Completed,
            PaymentMethod = "revenuecat",
            PaidAt = DateTimeOffset.UtcNow,
            WebhookPayload = System.Text.Json.JsonSerializer.Serialize(ev)
        };

        db.Transactions.Add(newTxn);
        await db.SaveChangesAsync(ct);

        await notificationService.SendToUserAsync(userId,
            "Ödeme Alındı",
            $"Yolculuk ücretiniz ({newTxn.Amount:F2} {newTxn.Currency}) başarıyla alındı.",
            new Dictionary<string, string> { ["screen"] = "receipt", ["rideId"] = latestPendingPassenger.RideId.ToString() },
            ct);
    }

    private async Task HandleRefundAsync(RevenueCatEvent ev, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(ev.TransactionId)) return;

        var txn = await db.Transactions.FirstOrDefaultAsync(
            t => t.RevenuecatTransactionId == ev.TransactionId, ct);

        if (txn is null) return;

        txn.Status = TransactionStatus.Refunded;
        txn.RefundAmount = ev.Price;
        txn.RefundedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        if (!Guid.TryParse(ev.AppUserId, out var userId)) return;
        await notificationService.SendToUserAsync(userId,
            "İade İşlemi",
            "Ödemeniz başarıyla iade edilmiştir.",
            null, ct);
    }
}
