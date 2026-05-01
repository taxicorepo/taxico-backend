using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Taxico.Entities;
using Taxico.Enums;

namespace Taxico.Data;

public class TaxicoDbContext(DbContextOptions<TaxicoDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRoleEntry> UserRoles => Set<UserRoleEntry>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<DriverDocument> DriverDocuments => Set<DriverDocument>();
    public DbSet<SavedAddress> SavedAddresses => Set<SavedAddress>();
    public DbSet<Ride> Rides => Set<Ride>();
    public DbSet<RidePassenger> RidePassengers => Set<RidePassenger>();
    public DbSet<RideRoute> RideRoutes => Set<RideRoute>();
    public DbSet<ShareRequest> ShareRequests => Set<ShareRequest>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<PricingRule> PricingRules => Set<PricingRule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("postgis");

        ConfigureEnums(modelBuilder);
        ConfigureUsers(modelBuilder);
        ConfigureUserRoles(modelBuilder);
        ConfigureRefreshTokens(modelBuilder);
        ConfigureDrivers(modelBuilder);
        ConfigureVehicles(modelBuilder);
        ConfigureDriverDocuments(modelBuilder);
        ConfigureSavedAddresses(modelBuilder);
        ConfigureRides(modelBuilder);
        ConfigureRidePassengers(modelBuilder);
        ConfigureRideRoutes(modelBuilder);
        ConfigureShareRequests(modelBuilder);
        ConfigureTransactions(modelBuilder);
        ConfigureRatings(modelBuilder);
        ConfigureComplaints(modelBuilder);
        ConfigureDeviceTokens(modelBuilder);
        ConfigurePricingRules(modelBuilder);
    }

    private static void ConfigureEnums(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresEnum<UserRole>("taxico", "user_role");
        modelBuilder.HasPostgresEnum<RideType>();
        modelBuilder.HasPostgresEnum<RideStatus>();
        modelBuilder.HasPostgresEnum<PassengerStatus>();
        modelBuilder.HasPostgresEnum<ShareRequestStatus>();
        modelBuilder.HasPostgresEnum<TransactionStatus>();
        modelBuilder.HasPostgresEnum<DocumentStatus>();
    }

    private static void ConfigureUsers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.Phone).HasColumnName("Phone").HasMaxLength(20).IsRequired();
            e.Property(x => x.PhoneVerified).HasColumnName("PhoneVerified").HasDefaultValue(false);
            e.Property(x => x.FullName).HasColumnName("FullName").HasMaxLength(120).IsRequired();
            e.Property(x => x.Email).HasColumnName("Email").HasMaxLength(180);
            e.Property(x => x.PasswordHash).HasColumnName("PasswordHash");
            e.Property(x => x.ProfilePhoto).HasColumnName("ProfilePhoto");
            e.Property(x => x.IsActive).HasColumnName("IsActive").HasDefaultValue(true);
            e.Property(x => x.IsBanned).HasColumnName("IsBanned").HasDefaultValue(false);
            e.Property(x => x.BanReason).HasColumnName("BanReason");
            e.Property(x => x.OnesignalPlayerId).HasColumnName("OnesignalPlayerId").HasMaxLength(100);
            e.Property(x => x.RevenuecatCustomerId).HasColumnName("RevenuecatCustomerId").HasMaxLength(100);
            e.Property(x => x.PreferredLanguage).HasColumnName("PreferredLanguage").HasMaxLength(5).HasDefaultValue("tr");
            e.Property(x => x.LastSeenAt).HasColumnName("LastSeenAt");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");
            e.Property(x => x.UpdatedAt).HasColumnName("UpdatedAt").HasDefaultValueSql("NOW()");
            e.Property(x => x.DeletedAt).HasColumnName("DeletedAt");

            e.HasIndex(x => x.Phone).IsUnique().HasDatabaseName("idx_users_phone");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("idx_users_email").HasFilter("\"Email\" IS NOT NULL");
            e.HasIndex(x => x.RevenuecatCustomerId).IsUnique().HasDatabaseName("idx_users_revenuecat").HasFilter("\"RevenuecatCustomerId\" IS NOT NULL");
            e.HasIndex(x => x.DeletedAt).HasDatabaseName("idx_users_deleted_at");
            e.HasIndex(x => x.LastSeenAt).HasDatabaseName("idx_users_last_seen");

            e.HasQueryFilter(x => x.DeletedAt == null);
        });
    }

    private static void ConfigureUserRoles(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserRoleEntry>(e =>
        {
            e.ToTable("UserRoles");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.UserId).HasColumnName("UserId").IsRequired();
            e.Property(x => x.Role).HasColumnName("Role").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => new { x.UserId, x.Role }).IsUnique().HasDatabaseName("idx_user_roles_unique");
            e.HasIndex(x => x.Role).HasDatabaseName("idx_user_roles_role");

            e.HasOne(x => x.User)
                .WithMany(x => x.Roles)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasQueryFilter(x => x.User.DeletedAt == null);
        });
    }

    private static void ConfigureRefreshTokens(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable("RefreshTokens");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.Token).HasColumnName("Token").HasMaxLength(200).IsRequired();
            e.Property(x => x.UserId).HasColumnName("UserId").IsRequired();
            e.Property(x => x.ExpiresAt).HasColumnName("ExpiresAt").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");
            e.Property(x => x.RevokedAt).HasColumnName("RevokedAt");

            e.Ignore(x => x.IsActive);

            e.HasIndex(x => x.Token).IsUnique().HasDatabaseName("idx_refresh_tokens_token");
            e.HasIndex(x => x.UserId).HasDatabaseName("idx_refresh_tokens_user_id");
            e.HasIndex(x => x.ExpiresAt).HasDatabaseName("idx_refresh_tokens_expires");

            e.HasOne(x => x.User)
                .WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasQueryFilter(x => x.User.DeletedAt == null);
        });
    }

    private static void ConfigureDrivers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Driver>(e =>
        {
            e.ToTable("Drivers");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.UserId).HasColumnName("UserId").IsRequired();
            e.Property(x => x.LicenseNumber).HasColumnName("LicenseNumber").HasMaxLength(30).IsRequired();
            e.Property(x => x.LicenseExpiry).HasColumnName("LicenseExpiry").IsRequired();
            e.Property(x => x.IsApproved).HasColumnName("IsApproved").HasDefaultValue(false);
            e.Property(x => x.IsOnline).HasColumnName("IsOnline").HasDefaultValue(false);
            e.Property(x => x.CurrentLocation).HasColumnName("CurrentLocation").HasColumnType("geography(Point,4326)");
            e.Property(x => x.LocationUpdatedAt).HasColumnName("LocationUpdatedAt");
            e.Property(x => x.AvgRating).HasColumnName("AvgRating").HasPrecision(3, 2).HasDefaultValue(5.00m);
            e.Property(x => x.TotalRides).HasColumnName("TotalRides").HasDefaultValue(0);
            e.Property(x => x.TotalEarnings).HasColumnName("TotalEarnings").HasPrecision(12, 2).HasDefaultValue(0.00m);
            e.Property(x => x.AcceptanceRate).HasColumnName("AcceptanceRate").HasPrecision(5, 2).HasDefaultValue(100.00m);
            e.Property(x => x.City).HasColumnName("City").HasMaxLength(80).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");
            e.Property(x => x.UpdatedAt).HasColumnName("UpdatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => x.UserId).IsUnique().HasDatabaseName("idx_drivers_user_id");
            e.HasIndex(x => x.CurrentLocation).HasDatabaseName("idx_drivers_location").HasMethod("GIST");
            e.HasIndex(x => new { x.IsOnline, x.City }).HasDatabaseName("idx_drivers_online_city");
            e.HasIndex(x => x.IsApproved).HasDatabaseName("idx_drivers_approved");
            e.HasIndex(x => x.LicenseNumber).IsUnique().HasDatabaseName("idx_drivers_license");

            e.HasOne(x => x.User)
                .WithOne(x => x.Driver)
                .HasForeignKey<Driver>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasQueryFilter(x => x.User.DeletedAt == null);
        });
    }

    private static void ConfigureVehicles(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Vehicle>(e =>
        {
            e.ToTable("Vehicles");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.DriverId).HasColumnName("DriverId").IsRequired();
            e.Property(x => x.Plate).HasColumnName("Plate").HasMaxLength(15).IsRequired();
            e.Property(x => x.Brand).HasColumnName("Brand").HasMaxLength(60).IsRequired();
            e.Property(x => x.Model).HasColumnName("Model").HasMaxLength(60).IsRequired();
            e.Property(x => x.Year).HasColumnName("Year").IsRequired();
            e.Property(x => x.Color).HasColumnName("Color").HasMaxLength(40).IsRequired();
            e.Property(x => x.PassengerCapacity).HasColumnName("PassengerCapacity").HasDefaultValue((short)4);
            e.Property(x => x.IsActive).HasColumnName("IsActive").HasDefaultValue(true);
            e.Property(x => x.PhotoUrl).HasColumnName("PhotoUrl");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => x.Plate).IsUnique().HasDatabaseName("idx_vehicles_plate");

            e.HasOne(x => x.Driver)
                .WithMany(x => x.Vehicles)
                .HasForeignKey(x => x.DriverId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureDriverDocuments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DriverDocument>(e =>
        {
            e.ToTable("DriverDocuments");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.DriverId).HasColumnName("DriverId").IsRequired();
            e.Property(x => x.DocType).HasColumnName("DocType").HasMaxLength(40).IsRequired();
            e.Property(x => x.FileUrl).HasColumnName("FileUrl").IsRequired();
            e.Property(x => x.Status).HasColumnName("Status").HasDefaultValue(DocumentStatus.Pending);
            e.Property(x => x.ExpiryDate).HasColumnName("ExpiryDate");
            e.Property(x => x.RejectionNote).HasColumnName("RejectionNote");
            e.Property(x => x.ReviewedBy).HasColumnName("ReviewedBy");
            e.Property(x => x.ReviewedAt).HasColumnName("ReviewedAt");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasOne(x => x.Driver)
                .WithMany(x => x.Documents)
                .HasForeignKey(x => x.DriverId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Reviewer)
                .WithMany(x => x.ReviewedDocuments)
                .HasForeignKey(x => x.ReviewedBy)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureSavedAddresses(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SavedAddress>(e =>
        {
            e.ToTable("SavedAddresses");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.UserId).HasColumnName("UserId").IsRequired();
            e.Property(x => x.Label).HasColumnName("Label").HasMaxLength(40).IsRequired();
            e.Property(x => x.Title).HasColumnName("Title").HasMaxLength(200).IsRequired();
            e.Property(x => x.Location).HasColumnName("Location").HasColumnType("geography(Point,4326)").IsRequired();
            e.Property(x => x.IsDefault).HasColumnName("IsDefault").HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasOne(x => x.User)
                .WithMany(x => x.SavedAddresses)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasQueryFilter(x => x.User.DeletedAt == null);
        });
    }

    private static void ConfigureRides(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ride>(e =>
        {
            e.ToTable("Rides");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.DriverId).HasColumnName("DriverId");
            e.Property(x => x.VehicleId).HasColumnName("VehicleId");
            e.Property(x => x.RideType).HasColumnName("RideType").HasDefaultValue(RideType.Solo);
            e.Property(x => x.Status).HasColumnName("Status").HasDefaultValue(RideStatus.Searching);
            e.Property(x => x.MaxPassengers).HasColumnName("MaxPassengers").HasDefaultValue((short)1);
            e.Property(x => x.CurrentPassengers).HasColumnName("CurrentPassengers").HasDefaultValue((short)1);
            e.Property(x => x.OriginAddress).HasColumnName("OriginAddress").IsRequired();
            e.Property(x => x.DestinationAddress).HasColumnName("DestinationAddress").IsRequired();
            e.Property(x => x.OriginLocation).HasColumnName("OriginLocation").HasColumnType("geography(Point,4326)").IsRequired();
            e.Property(x => x.DestinationLocation).HasColumnName("DestinationLocation").HasColumnType("geography(Point,4326)").IsRequired();
            e.Property(x => x.TotalDistanceKm).HasColumnName("TotalDistanceKm").HasPrecision(8, 3);
            e.Property(x => x.TotalDurationMin).HasColumnName("TotalDurationMin");
            e.Property(x => x.BaseFare).HasColumnName("BaseFare").HasPrecision(10, 2);
            e.Property(x => x.SurgeMultiplier).HasColumnName("SurgeMultiplier").HasPrecision(4, 2).HasDefaultValue(1.00m);
            e.Property(x => x.StartedAt).HasColumnName("StartedAt");
            e.Property(x => x.CompletedAt).HasColumnName("CompletedAt");
            e.Property(x => x.CancelledAt).HasColumnName("CancelledAt");
            e.Property(x => x.CancellationReason).HasColumnName("CancellationReason");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");
            e.Property(x => x.UpdatedAt).HasColumnName("UpdatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => x.Status).HasDatabaseName("idx_rides_status");
            e.HasIndex(x => x.DriverId).HasDatabaseName("idx_rides_driver_id");
            e.HasIndex(x => x.RideType).HasDatabaseName("idx_rides_type");
            e.HasIndex(x => x.OriginLocation).HasDatabaseName("idx_rides_origin").HasMethod("GIST");
            e.HasIndex(x => x.CreatedAt).HasDatabaseName("idx_rides_created_at");

            e.HasOne(x => x.Driver)
                .WithMany(x => x.Rides)
                .HasForeignKey(x => x.DriverId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(x => x.Vehicle)
                .WithMany(x => x.Rides)
                .HasForeignKey(x => x.VehicleId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureRidePassengers(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RidePassenger>(e =>
        {
            e.ToTable("RidePassengers");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.RideId).HasColumnName("RideId").IsRequired();
            e.Property(x => x.UserId).HasColumnName("UserId").IsRequired();
            e.Property(x => x.Status).HasColumnName("Status").HasDefaultValue(PassengerStatus.Waiting);
            e.Property(x => x.PickupAddress).HasColumnName("PickupAddress").IsRequired();
            e.Property(x => x.DropoffAddress).HasColumnName("DropoffAddress").IsRequired();
            e.Property(x => x.PickupLocation).HasColumnName("PickupLocation").HasColumnType("geography(Point,4326)").IsRequired();
            e.Property(x => x.DropoffLocation).HasColumnName("DropoffLocation").HasColumnType("geography(Point,4326)").IsRequired();
            e.Property(x => x.SegmentDistanceKm).HasColumnName("SegmentDistanceKm").HasPrecision(8, 3);
            e.Property(x => x.SegmentDurationMin).HasColumnName("SegmentDurationMin");
            e.Property(x => x.FareAmount).HasColumnName("FareAmount").HasPrecision(10, 2).IsRequired();
            e.Property(x => x.DiscountAmount).HasColumnName("DiscountAmount").HasPrecision(10, 2);
            e.Property(x => x.FinalFare).HasColumnName("FinalFare").HasPrecision(10, 2).IsRequired();
            e.Property(x => x.PickedUpAt).HasColumnName("PickedUpAt");
            e.Property(x => x.DroppedOffAt).HasColumnName("DroppedOffAt");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");
            e.Property(x => x.UpdatedAt).HasColumnName("UpdatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => x.RideId).HasDatabaseName("idx_ridepass_ride_id");
            e.HasIndex(x => x.UserId).HasDatabaseName("idx_ridepass_user_id");
            e.HasIndex(x => x.Status).HasDatabaseName("idx_ridepass_status");

            e.HasOne(x => x.Ride)
                .WithMany(x => x.Passengers)
                .HasForeignKey(x => x.RideId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.User)
                .WithMany(x => x.RidePassengers)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasQueryFilter(x => x.User.DeletedAt == null);
        });
    }

    private static void ConfigureRideRoutes(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RideRoute>(e =>
        {
            e.ToTable("RideRoutes");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.RideId).HasColumnName("RideId").IsRequired();
            e.Property(x => x.PolylineEncoded).HasColumnName("PolylineEncoded");
            e.Property(x => x.WaypointsJson).HasColumnName("Waypoints").HasColumnType("jsonb");
            e.Property(x => x.LegsJson).HasColumnName("Legs").HasColumnType("jsonb");
            e.Property(x => x.DistanceKm).HasColumnName("DistanceKm").HasPrecision(8, 3);
            e.Property(x => x.DurationMin).HasColumnName("DurationMin");
            e.Property(x => x.RouteLine).HasColumnName("RouteLine").HasColumnType("geography(LineString,4326)");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");
            e.Property(x => x.UpdatedAt).HasColumnName("UpdatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => x.RideId).IsUnique().HasDatabaseName("idx_rideroute_ride_id");

            e.HasOne(x => x.Ride)
                .WithOne(x => x.Route)
                .HasForeignKey<RideRoute>(x => x.RideId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureShareRequests(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShareRequest>(e =>
        {
            e.ToTable("ShareRequests");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.RideId).HasColumnName("RideId").IsRequired();
            e.Property(x => x.RequestingPassengerId).HasColumnName("RequestingPassengerId").IsRequired();
            e.Property(x => x.ExistingPassengerId).HasColumnName("ExistingPassengerId").IsRequired();
            e.Property(x => x.Status).HasColumnName("Status").HasDefaultValue(ShareRequestStatus.Pending);
            e.Property(x => x.DetourDistanceKm).HasColumnName("DetourDistanceKm").HasPrecision(8, 3);
            e.Property(x => x.DetourDurationMin).HasColumnName("DetourDurationMin");
            e.Property(x => x.PriceDiscountPct).HasColumnName("PriceDiscountPct").HasPrecision(5, 2);
            e.Property(x => x.ExpiresAt).HasColumnName("ExpiresAt").HasDefaultValueSql("NOW() + INTERVAL '30 seconds'");
            e.Property(x => x.RespondedAt).HasColumnName("RespondedAt");
            e.Property(x => x.RejectionReason).HasColumnName("RejectionReason");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => x.RideId).HasDatabaseName("idx_sharereq_ride_id");
            e.HasIndex(x => x.Status).HasDatabaseName("idx_sharereq_status");
            e.HasIndex(x => x.ExpiresAt).HasDatabaseName("idx_sharereq_expires");
            e.HasIndex(x => new { x.ExistingPassengerId, x.Status }).HasDatabaseName("idx_sharereq_existing_pass");

            e.HasOne(x => x.Ride)
                .WithMany(x => x.ShareRequests)
                .HasForeignKey(x => x.RideId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.RequestingPassenger)
                .WithMany(x => x.ShareRequestsMade)
                .HasForeignKey(x => x.RequestingPassengerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.ExistingPassenger)
                .WithMany(x => x.ShareRequestsReceived)
                .HasForeignKey(x => x.ExistingPassengerId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasQueryFilter(x => x.RequestingPassenger.DeletedAt == null && x.ExistingPassenger.DeletedAt == null);
        });
    }

    private static void ConfigureTransactions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Transaction>(e =>
        {
            e.ToTable("Transactions");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.RidePassengerId).HasColumnName("RidePassengerId").IsRequired();
            e.Property(x => x.RevenuecatTransactionId).HasColumnName("RevenuecatTransactionId").HasMaxLength(100);
            e.Property(x => x.RevenuecatProductId).HasColumnName("RevenuecatProductId").HasMaxLength(100);
            e.Property(x => x.Amount).HasColumnName("Amount").HasPrecision(10, 2).IsRequired();
            e.Property(x => x.Currency).HasColumnName("Currency").HasMaxLength(3).HasDefaultValue("TRY");
            e.Property(x => x.Status).HasColumnName("Status").HasDefaultValue(TransactionStatus.Pending);
            e.Property(x => x.PaymentMethod).HasColumnName("PaymentMethod").HasMaxLength(40);
            e.Property(x => x.RefundAmount).HasColumnName("RefundAmount").HasPrecision(10, 2);
            e.Property(x => x.RefundedAt).HasColumnName("RefundedAt");
            e.Property(x => x.WebhookPayload).HasColumnName("WebhookPayload").HasColumnType("jsonb");
            e.Property(x => x.FailedReason).HasColumnName("FailedReason");
            e.Property(x => x.RetryCount).HasColumnName("RetryCount").HasDefaultValue((short)0);
            e.Property(x => x.PaidAt).HasColumnName("PaidAt");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => x.RidePassengerId).HasDatabaseName("idx_txn_ride_passenger");
            e.HasIndex(x => x.Status).HasDatabaseName("idx_txn_status");
            e.HasIndex(x => x.RevenuecatTransactionId).IsUnique().HasDatabaseName("idx_txn_revenuecat_id").HasFilter("\"RevenuecatTransactionId\" IS NOT NULL");
            e.HasIndex(x => x.PaidAt).HasDatabaseName("idx_txn_paid_at");

            e.HasOne(x => x.RidePassenger)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.RidePassengerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureRatings(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Rating>(e =>
        {
            e.ToTable("Ratings");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.RideId).HasColumnName("RideId").IsRequired();
            e.Property(x => x.FromUserId).HasColumnName("FromUserId").IsRequired();
            e.Property(x => x.ToUserId).HasColumnName("ToUserId").IsRequired();
            e.Property(x => x.Score).HasColumnName("Score").IsRequired();
            e.Property(x => x.Comment).HasColumnName("Comment");
            e.Property(x => x.Tags).HasColumnName("Tags").HasColumnType("text[]");
            e.Property(x => x.IsVisible).HasColumnName("IsVisible").HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => new { x.RideId, x.FromUserId }).IsUnique().HasDatabaseName("idx_ratings_unique_rater");
            e.HasIndex(x => x.ToUserId).HasDatabaseName("idx_ratings_to_user");

            e.ToTable(t => t.HasCheckConstraint("chk_rating_score", "\"Score\" BETWEEN 1 AND 5"));

            e.HasOne(x => x.Ride)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.RideId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.FromUser)
                .WithMany(x => x.RatingsGiven)
                .HasForeignKey(x => x.FromUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.ToUser)
                .WithMany(x => x.RatingsReceived)
                .HasForeignKey(x => x.ToUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasQueryFilter(x => x.FromUser.DeletedAt == null && x.ToUser.DeletedAt == null);
        });
    }

    private static void ConfigureComplaints(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Complaint>(e =>
        {
            e.ToTable("Complaints");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.RideId).HasColumnName("RideId");
            e.Property(x => x.ReportedBy).HasColumnName("ReportedBy").IsRequired();
            e.Property(x => x.ReportedUser).HasColumnName("ReportedUser");
            e.Property(x => x.Type).HasColumnName("Type").HasMaxLength(40).IsRequired();
            e.Property(x => x.Description).HasColumnName("Description").IsRequired();
            e.Property(x => x.IsEmergency).HasColumnName("IsEmergency").HasDefaultValue(false);
            e.Property(x => x.Location).HasColumnName("Location").HasColumnType("geography(Point,4326)");
            e.Property(x => x.Status).HasColumnName("Status").HasMaxLength(20).HasDefaultValue("OPEN");
            e.Property(x => x.Resolution).HasColumnName("Resolution");
            e.Property(x => x.ResolvedBy).HasColumnName("ResolvedBy");
            e.Property(x => x.ResolvedAt).HasColumnName("ResolvedAt");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => x.ReportedBy).HasDatabaseName("idx_complaints_reported_by");
            e.HasIndex(x => x.Status).HasDatabaseName("idx_complaints_status");
            e.HasIndex(x => x.IsEmergency).HasDatabaseName("idx_complaints_emergency");

            e.HasOne(x => x.Ride)
                .WithMany(x => x.Complaints)
                .HasForeignKey(x => x.RideId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(x => x.Reporter)
                .WithMany(x => x.ComplaintsReported)
                .HasForeignKey(x => x.ReportedBy)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.ReportedUserNavigation)
                .WithMany(x => x.ComplaintsAgainst)
                .HasForeignKey(x => x.ReportedUser)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(x => x.Resolver)
                .WithMany()
                .HasForeignKey(x => x.ResolvedBy)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasQueryFilter(x => x.Reporter.DeletedAt == null);
        });
    }

    private static void ConfigureDeviceTokens(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DeviceToken>(e =>
        {
            e.ToTable("DeviceTokens");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.UserId).HasColumnName("UserId").IsRequired();
            e.Property(x => x.PlayerId).HasColumnName("PlayerId").HasMaxLength(100).IsRequired();
            e.Property(x => x.Platform).HasColumnName("Platform").HasMaxLength(10).IsRequired();
            e.Property(x => x.DeviceModel).HasColumnName("DeviceModel").HasMaxLength(80);
            e.Property(x => x.OsVersion).HasColumnName("OsVersion").HasMaxLength(20);
            e.Property(x => x.AppVersion).HasColumnName("AppVersion").HasMaxLength(20);
            e.Property(x => x.IsActive).HasColumnName("IsActive").HasDefaultValue(true);
            e.Property(x => x.LastUsedAt).HasColumnName("LastUsedAt");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => x.PlayerId).IsUnique().HasDatabaseName("idx_devicetokens_player_id");
            e.HasIndex(x => new { x.UserId, x.IsActive }).HasDatabaseName("idx_devicetokens_user_active");

            e.HasOne(x => x.User)
                .WithMany(x => x.DeviceTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasQueryFilter(x => x.User.DeletedAt == null);
        });
    }

    private static void ConfigurePricingRules(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PricingRule>(e =>
        {
            e.ToTable("PricingRules");
            e.HasKey(x => x.Id);

            e.Property(x => x.Id).HasColumnName("Id").HasDefaultValueSql("gen_random_uuid()");
            e.Property(x => x.City).HasColumnName("City").HasMaxLength(80).IsRequired();
            e.Property(x => x.RideType).HasColumnName("RideType").IsRequired();
            e.Property(x => x.BaseFare).HasColumnName("BaseFare").HasPrecision(8, 2).IsRequired();
            e.Property(x => x.PerKmRate).HasColumnName("PerKmRate").HasPrecision(6, 2).IsRequired();
            e.Property(x => x.PerMinuteRate).HasColumnName("PerMinuteRate").HasPrecision(6, 2).IsRequired();
            e.Property(x => x.SurgeStartHour).HasColumnName("SurgeStartHour");
            e.Property(x => x.SurgeEndHour).HasColumnName("SurgeEndHour");
            e.Property(x => x.SurgeMultiplier).HasColumnName("SurgeMultiplier").HasPrecision(4, 2).HasDefaultValue(1.00m);
            e.Property(x => x.IsActive).HasColumnName("IsActive").HasDefaultValue(true);
            e.Property(x => x.ValidFrom).HasColumnName("ValidFrom").IsRequired();
            e.Property(x => x.ValidUntil).HasColumnName("ValidUntil");
            e.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasDefaultValueSql("NOW()");

            e.HasIndex(x => new { x.City, x.RideType, x.IsActive }).HasDatabaseName("idx_pricing_city_type");
        });
    }
}
