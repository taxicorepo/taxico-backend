using Taxico.Enums;

namespace Taxico.Entities;

public class PricingRule
{
    public Guid Id { get; set; }
    public string City { get; set; } = null!;
    public RideType RideType { get; set; }
    public decimal BaseFare { get; set; }
    public decimal PerKmRate { get; set; }
    public decimal PerMinuteRate { get; set; }
    public short? SurgeStartHour { get; set; }
    public short? SurgeEndHour { get; set; }
    public decimal SurgeMultiplier { get; set; }
    public bool IsActive { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
