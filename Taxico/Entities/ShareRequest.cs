using Taxico.Enums;

namespace Taxico.Entities;

public class ShareRequest
{
    public Guid Id { get; set; }
    public Guid RideId { get; set; }
    public Guid RequestingPassengerId { get; set; }
    public Guid ExistingPassengerId { get; set; }
    public ShareRequestStatus Status { get; set; }
    public decimal? DetourDistanceKm { get; set; }
    public short? DetourDurationMin { get; set; }
    public decimal? PriceDiscountPct { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Ride Ride { get; set; } = null!;
    public User RequestingPassenger { get; set; } = null!;
    public User ExistingPassenger { get; set; } = null!;
}
