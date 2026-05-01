using Taxico.Enums;

namespace Taxico.Entities;

public class Transaction
{
    public Guid Id { get; set; }
    public Guid RidePassengerId { get; set; }
    public string? RevenuecatTransactionId { get; set; }
    public string? RevenuecatProductId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "TRY";
    public TransactionStatus Status { get; set; }
    public string? PaymentMethod { get; set; }
    public decimal? RefundAmount { get; set; }
    public DateTimeOffset? RefundedAt { get; set; }
    public string? WebhookPayload { get; set; }
    public string? FailedReason { get; set; }
    public short RetryCount { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public RidePassenger RidePassenger { get; set; } = null!;
}
