using NetTopologySuite.Geometries;
using Taxico.Enums;

namespace Taxico.Entities;

public class Ride
{
    public Guid Id { get; set; }
    public Guid? DriverId { get; set; }
    public Guid? VehicleId { get; set; }
    public RideType RideType { get; set; }
    public RideStatus Status { get; set; }
    public short MaxPassengers { get; set; }
    public short CurrentPassengers { get; set; }
    public string OriginAddress { get; set; } = null!;
    public string DestinationAddress { get; set; } = null!;
    public Point OriginLocation { get; set; } = null!;
    public Point DestinationLocation { get; set; } = null!;
    public decimal? TotalDistanceKm { get; set; }
    public short? TotalDurationMin { get; set; }
    public decimal? BaseFare { get; set; }
    public decimal SurgeMultiplier { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Driver? Driver { get; set; }
    public Vehicle? Vehicle { get; set; }
    public RideRoute? Route { get; set; }
    public ICollection<RidePassenger> Passengers { get; set; } = [];
    public ICollection<ShareRequest> ShareRequests { get; set; } = [];
    public ICollection<Rating> Ratings { get; set; } = [];
    public ICollection<Complaint> Complaints { get; set; } = [];
}
