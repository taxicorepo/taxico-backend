using NetTopologySuite.Geometries;

namespace Taxico.Entities;

public class RideRoute
{
    public Guid Id { get; set; }
    public Guid RideId { get; set; }
    public string? PolylineEncoded { get; set; }
    public string? WaypointsJson { get; set; }
    public string? LegsJson { get; set; }
    public decimal? DistanceKm { get; set; }
    public short? DurationMin { get; set; }
    public LineString? RouteLine { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Ride Ride { get; set; } = null!;
}
