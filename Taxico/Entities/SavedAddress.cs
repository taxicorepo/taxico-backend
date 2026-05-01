using NetTopologySuite.Geometries;

namespace Taxico.Entities;

public class SavedAddress
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Label { get; set; } = null!;
    public string Title { get; set; } = null!;
    public Point Location { get; set; } = null!;
    public bool IsDefault { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public User User { get; set; } = null!;
}
