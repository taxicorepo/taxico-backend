using System.Text.Json.Serialization;

namespace Taxico.DTOs.Webhooks;

public class RevenueCatWebhookPayload
{
    [JsonPropertyName("api_version")]
    public string ApiVersion { get; set; } = null!;

    [JsonPropertyName("event")]
    public RevenueCatEvent Event { get; set; } = null!;
}

public class RevenueCatEvent
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = null!;

    [JsonPropertyName("type")]
    public string Type { get; set; } = null!;

    [JsonPropertyName("app_user_id")]
    public string AppUserId { get; set; } = null!;

    [JsonPropertyName("original_app_user_id")]
    public string OriginalAppUserId { get; set; } = null!;

    [JsonPropertyName("product_id")]
    public string? ProductId { get; set; }

    [JsonPropertyName("transaction_id")]
    public string? TransactionId { get; set; }

    [JsonPropertyName("original_transaction_id")]
    public string? OriginalTransactionId { get; set; }

    [JsonPropertyName("price")]
    public decimal? Price { get; set; }

    [JsonPropertyName("currency")]
    public string? Currency { get; set; }

    [JsonPropertyName("purchased_at_ms")]
    public long? PurchasedAtMs { get; set; }

    [JsonPropertyName("expiration_at_ms")]
    public long? ExpirationAtMs { get; set; }

    [JsonPropertyName("environment")]
    public string? Environment { get; set; }
}
