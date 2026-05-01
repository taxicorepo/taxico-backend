namespace Taxico.Entities;

public class Rating
{
    public Guid Id { get; set; }
    public Guid RideId { get; set; }
    public Guid FromUserId { get; set; }
    public Guid ToUserId { get; set; }
    public short Score { get; set; }
    public string? Comment { get; set; }
    public string[]? Tags { get; set; }
    public bool IsVisible { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Ride Ride { get; set; } = null!;
    public User FromUser { get; set; } = null!;
    public User ToUser { get; set; } = null!;
}
