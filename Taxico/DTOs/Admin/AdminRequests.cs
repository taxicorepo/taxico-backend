using Taxico.Enums;

namespace Taxico.DTOs.Admin;

public record ReviewDocumentRequest(DocumentStatus Status, string? RejectionNote);

public record BanUserRequest(string Reason);

public record ResolveComplaintRequest(string Resolution);

public record CreatePricingRuleRequest(
    string City,
    RideType RideType,
    decimal BaseFare,
    decimal PerKmRate,
    decimal PerMinuteRate,
    short? SurgeStartHour,
    short? SurgeEndHour,
    decimal SurgeMultiplier,
    DateOnly ValidFrom,
    DateOnly? ValidUntil);

public record AdminUserFilterRequest(
    string? Search,
    UserRole? Role,
    bool? IsBanned,
    int Page = 1,
    int PageSize = 20);
