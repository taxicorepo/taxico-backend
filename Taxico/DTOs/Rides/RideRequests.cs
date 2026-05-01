using Taxico.Enums;

namespace Taxico.DTOs.Rides;

public record CreateRideRequest(
    string OriginAddress,
    string DestinationAddress,
    double OriginLat,
    double OriginLng,
    double DestinationLat,
    double DestinationLng,
    RideType RideType,
    short MaxPassengers = 1);

public record UpdateRideStatusRequest(RideStatus Status, string? Reason);

public record PickupDropoffRequest(Guid PassengerId);

public record EarlyDropoffRequest(double CurrentLat, double CurrentLng, string CurrentAddress);

public record CancelRideRequest(string Reason);
