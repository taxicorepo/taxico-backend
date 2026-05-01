namespace Taxico.DTOs.Ratings;

public record CreateRatingRequest(
    Guid RideId,
    Guid ToUserId,
    byte Score,
    string? Comment,
    string[]? Tags);
