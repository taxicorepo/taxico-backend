using NetTopologySuite.Geometries;

namespace Taxico.Entities;

public class Driver
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string LicenseNumber { get; set; } = null!;
    public DateOnly LicenseExpiry { get; set; }
    public bool IsApproved { get; set; }
    public bool IsOnline { get; set; }
    public Point? CurrentLocation { get; set; }
    public DateTimeOffset? LocationUpdatedAt { get; set; }
    public decimal AvgRating { get; set; }
    public int TotalRides { get; set; }
    public decimal TotalEarnings { get; set; }
    public decimal AcceptanceRate { get; set; }
    public string City { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public User User { get; set; } = null!;
    public ICollection<Vehicle> Vehicles { get; set; } = [];
    public ICollection<DriverDocument> Documents { get; set; } = [];
    public ICollection<Ride> Rides { get; set; } = [];
}
