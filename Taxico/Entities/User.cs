namespace Taxico.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Phone { get; set; } = null!;
    public bool PhoneVerified { get; set; }
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public string? PasswordHash { get; set; }
    public string? ProfilePhoto { get; set; }
    public bool IsActive { get; set; }
    public bool IsBanned { get; set; }
    public string? BanReason { get; set; }
    public string? OnesignalPlayerId { get; set; }
    public string? RevenuecatCustomerId { get; set; }
    public string PreferredLanguage { get; set; } = "tr";
    public DateTimeOffset? LastSeenAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public Driver? Driver { get; set; }
    public ICollection<UserRoleEntry> Roles { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
    public ICollection<SavedAddress> SavedAddresses { get; set; } = [];
    public ICollection<DeviceToken> DeviceTokens { get; set; } = [];
    public ICollection<Rating> RatingsGiven { get; set; } = [];
    public ICollection<Rating> RatingsReceived { get; set; } = [];
    public ICollection<Complaint> ComplaintsReported { get; set; } = [];
    public ICollection<Complaint> ComplaintsAgainst { get; set; } = [];
    public ICollection<ShareRequest> ShareRequestsMade { get; set; } = [];
    public ICollection<ShareRequest> ShareRequestsReceived { get; set; } = [];
    public ICollection<DriverDocument> ReviewedDocuments { get; set; } = [];
    public ICollection<RidePassenger> RidePassengers { get; set; } = [];
}
