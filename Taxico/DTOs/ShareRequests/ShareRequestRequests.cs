namespace Taxico.DTOs.ShareRequests;

public record RespondShareRequestRequest(bool Accept, string? RejectionReason);
