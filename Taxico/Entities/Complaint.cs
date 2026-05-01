using NetTopologySuite.Geometries;

namespace Taxico.Entities;

public class Complaint
{
    public Guid Id { get; set; }
    public Guid? RideId { get; set; }
    public Guid ReportedBy { get; set; }
    public Guid? ReportedUser { get; set; }
    public string Type { get; set; } = null!;
    public string Description { get; set; } = null!;
    public bool IsEmergency { get; set; }
    public Point? Location { get; set; }
    public string Status { get; set; } = "OPEN";
    public string? Resolution { get; set; }
    public Guid? ResolvedBy { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Ride? Ride { get; set; }
    public User Reporter { get; set; } = null!;
    public User? ReportedUserNavigation { get; set; }
    public User? Resolver { get; set; }
}
