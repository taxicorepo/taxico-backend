using Taxico.Enums;

namespace Taxico.Entities;

public class DriverDocument
{
    public Guid Id { get; set; }
    public Guid DriverId { get; set; }
    public string DocType { get; set; } = null!;
    public string FileUrl { get; set; } = null!;
    public DocumentStatus Status { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? RejectionNote { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Driver Driver { get; set; } = null!;
    public User? Reviewer { get; set; }
}
