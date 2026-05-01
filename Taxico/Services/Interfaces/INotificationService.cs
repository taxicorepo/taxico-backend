namespace Taxico.Services.Interfaces;

public interface INotificationService
{
    Task SendToPlayerAsync(string playerId, string title, string body, IDictionary<string, string>? data = null, CancellationToken ct = default);
    Task SendToUserAsync(Guid userId, string title, string body, IDictionary<string, string>? data = null, CancellationToken ct = default);
    Task SendToMultipleUsersAsync(IEnumerable<Guid> userIds, string title, string body, IDictionary<string, string>? data = null, CancellationToken ct = default);
}
