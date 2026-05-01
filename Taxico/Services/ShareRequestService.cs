using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Taxico.Data;
using Taxico.DTOs.ShareRequests;
using Taxico.Entities;
using Taxico.Enums;
using Taxico.Hubs;
using Taxico.Services.Interfaces;

namespace Taxico.Services;

public class ShareRequestService(
    TaxicoDbContext db,
    IRouteCompatibilityService compatibilityService,
    INotificationService notificationService,
    IHubContext<RideHub> hubContext,
    ILogger<ShareRequestService> logger)
{
    private static readonly TimeSpan OfferTimeout = TimeSpan.FromSeconds(30);

    public async Task<ShareRequestDto> CreateShareRequestAsync(
        Guid requestingUserId,
        Guid rideId,
        double pickupLat, double pickupLng,
        double dropoffLat, double dropoffLng,
        string pickupAddress, string dropoffAddress,
        CancellationToken ct = default)
    {
        var existingRide = await db.Rides
            .Include(r => r.Driver)
            .Include(r => r.Passengers).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(r => r.Id == rideId
                && r.RideType == RideType.Shared
                && r.Status == RideStatus.InProgress
                && r.CurrentPassengers < r.MaxPassengers, ct)
            ?? throw new KeyNotFoundException("Uygun paylaşımlı yolculuk bulunamadı.");

        var existingPassenger = existingRide.Passengers
            .FirstOrDefault(p => p.Status == PassengerStatus.PickedUp)
            ?? throw new InvalidOperationException("Mevcut yolcuya ulaşılamadı.");

        var compatibility = await compatibilityService.CheckCompatibilityAsync(
            existingRide, pickupLat, pickupLng, dropoffLat, dropoffLng, ct);

        if (!compatibility.IsCompatible)
            throw new InvalidOperationException("Bu yolculukla rota uyumu sağlanamadı.");

        var shareRequest = new ShareRequest
        {
            RideId = rideId,
            RequestingPassengerId = requestingUserId,
            ExistingPassengerId = existingPassenger.UserId,
            Status = ShareRequestStatus.Pending,
            DetourDistanceKm = compatibility.DetourDistanceKm,
            DetourDurationMin = compatibility.DetourDurationMin,
            PriceDiscountPct = compatibility.DiscountPct,
            ExpiresAt = DateTimeOffset.UtcNow.Add(OfferTimeout)
        };

        db.ShareRequests.Add(shareRequest);
        await db.SaveChangesAsync(ct);

        var requestingUser = await db.Users.FindAsync([requestingUserId], ct);

        await notificationService.SendToUserAsync(existingPassenger.UserId,
            "Paylaşım Teklifi",
            $"{requestingUser?.FullName ?? "Bir yolcu"} yolculuğunuza katılmak istiyor. {compatibility.DiscountPct:F0}% indirim kazanabilirsiniz!",
            new Dictionary<string, string>
            {
                ["screen"] = "share_offer",
                ["shareRequestId"] = shareRequest.Id.ToString()
            }, ct);

        await hubContext.Clients.User(existingPassenger.UserId.ToString()).SendAsync("ShareRequestReceived",
            MapToDto(shareRequest, requestingUser?.FullName ?? "", requestingUser?.ProfilePhoto,
                pickupAddress, dropoffAddress, pickupLat, pickupLng, dropoffLat, dropoffLng,
                compatibility.NewFareForExisting), ct);

        return MapToDto(shareRequest, requestingUser?.FullName ?? "", requestingUser?.ProfilePhoto,
            pickupAddress, dropoffAddress, pickupLat, pickupLng, dropoffLat, dropoffLng,
            compatibility.NewFareForExisting);
    }

    public async Task<ShareRequestDto> RespondToShareRequestAsync(
        Guid userId, Guid shareRequestId, bool accept, string? rejectionReason, CancellationToken ct = default)
    {
        var request = await db.ShareRequests
            .Include(sr => sr.Ride).ThenInclude(r => r.Passengers)
            .Include(sr => sr.RequestingPassenger)
            .Include(sr => sr.ExistingPassenger)
            .FirstOrDefaultAsync(sr => sr.Id == shareRequestId, ct)
            ?? throw new KeyNotFoundException("Paylaşım talebi bulunamadı.");

        if (request.ExistingPassengerId != userId)
            throw new UnauthorizedAccessException("Bu talebe yanıt veremezsiniz.");

        if (request.Status != ShareRequestStatus.Pending)
            throw new InvalidOperationException("Bu talep zaten yanıtlanmış.");

        if (request.ExpiresAt < DateTimeOffset.UtcNow)
        {
            request.Status = ShareRequestStatus.TimedOut;
            await db.SaveChangesAsync(ct);
            throw new InvalidOperationException("Teklif süresi dolmuş.");
        }

        request.Status = accept ? ShareRequestStatus.Accepted : ShareRequestStatus.Rejected;
        request.RespondedAt = DateTimeOffset.UtcNow;
        request.RejectionReason = rejectionReason;

        if (accept)
        {
            await AddPassengerToRideAsync(request, ct);
        }
        else
        {
            await notificationService.SendToUserAsync(request.RequestingPassengerId,
                "Paylaşım Teklifi Reddedildi",
                "Yolculuk paylaşım teklifiniz reddedildi. Yeni bir taksi aranıyor.",
                null, ct);
        }

        await db.SaveChangesAsync(ct);

        return MapToDto(request, request.RequestingPassenger.FullName,
            request.RequestingPassenger.ProfilePhoto,
            request.Ride.OriginAddress, request.Ride.DestinationAddress,
            0, 0, 0, 0, 0);
    }

    private async Task AddPassengerToRideAsync(ShareRequest request, CancellationToken ct)
    {
        var ride = request.Ride;

        var existingPassenger = ride.Passengers.FirstOrDefault(p => p.UserId == request.ExistingPassengerId);
        if (existingPassenger is not null && request.PriceDiscountPct.HasValue)
        {
            existingPassenger.DiscountAmount = existingPassenger.FinalFare * (request.PriceDiscountPct.Value / 100m);
            existingPassenger.FinalFare -= existingPassenger.DiscountAmount.Value;
            existingPassenger.UpdatedAt = DateTimeOffset.UtcNow;
        }

        ride.CurrentPassengers++;
        ride.UpdatedAt = DateTimeOffset.UtcNow;

        await notificationService.SendToUserAsync(request.RequestingPassengerId,
            "Paylaşım Kabul Edildi",
            "Yolculuk paylaşım teklifiniz kabul edildi! Biniş noktanıza gidiliyor.",
            new Dictionary<string, string> { ["screen"] = "active_ride", ["rideId"] = ride.Id.ToString() },
            ct);

        await hubContext.Clients.Group($"ride:{ride.Id}").SendAsync("ShareRequestAccepted", new
        {
            rideId = ride.Id,
            shareRequestId = request.Id,
            requestingUserId = request.RequestingPassengerId
        }, ct);
    }

    private static ShareRequestDto MapToDto(
        ShareRequest sr, string requestingName, string? requestingPhoto,
        string pickupAddress, string dropoffAddress,
        double pickupLat, double pickupLng, double dropoffLat, double dropoffLng,
        decimal newFareForExisting) =>
        new(sr.Id, sr.RideId, requestingName, requestingPhoto,
            pickupAddress, dropoffAddress,
            pickupLat, pickupLng, dropoffLat, dropoffLng,
            sr.DetourDistanceKm, sr.DetourDurationMin, sr.PriceDiscountPct,
            newFareForExisting, sr.Status, sr.ExpiresAt, sr.CreatedAt);
}
