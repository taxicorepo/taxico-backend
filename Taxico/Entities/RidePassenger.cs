using NetTopologySuite.Geometries;
using Taxico.Enums;

namespace Taxico.Entities;

public class RidePassenger
{
    public Guid Id { get; set; }
    public Guid RideId { get; set; }
    public Guid UserId { get; set; }
    public PassengerStatus Status { get; set; }
    public string PickupAddress { get; set; } = null!;
    public string DropoffAddress { get; set; } = null!;
    public Point PickupLocation { get; set; } = null!;
    public Point DropoffLocation { get; set; } = null!;
    public decimal? SegmentDistanceKm { get; set; }
    public short? SegmentDurationMin { get; set; }
    public decimal FareAmount { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal FinalFare { get; set; }
    public DateTimeOffset? PickedUpAt { get; set; }
    public DateTimeOffset? DroppedOffAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Ride Ride { get; set; } = null!;
    public User User { get; set; } = null!;
    public ICollection<Transaction> Transactions { get; set; } = [];
}
