namespace Taxico.Entities;

public class Vehicle
{
    public Guid Id { get; set; }
    public Guid DriverId { get; set; }
    public string Plate { get; set; } = null!;
    public string Brand { get; set; } = null!;
    public string Model { get; set; } = null!;
    public short Year { get; set; }
    public string Color { get; set; } = null!;
    public short PassengerCapacity { get; set; }
    public bool IsActive { get; set; }
    public string? PhotoUrl { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Driver Driver { get; set; } = null!;
    public ICollection<Ride> Rides { get; set; } = [];
}
