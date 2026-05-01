namespace Taxico.DTOs.Complaints;

public record CreateComplaintRequest(
    Guid? RideId,
    Guid? ReportedUserId,
    string Type,
    string Description,
    bool IsEmergency,
    double? Latitude,
    double? Longitude);
