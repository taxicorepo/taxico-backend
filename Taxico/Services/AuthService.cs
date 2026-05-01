using Microsoft.EntityFrameworkCore;
using Taxico.Data;
using Taxico.DTOs.Auth;
using Taxico.Entities;
using Taxico.Enums;
using Taxico.Services.Interfaces;

namespace Taxico.Services;

public class AuthService(
    TaxicoDbContext db,
    IJwtService jwtService,
    IOtpService otpService,
    IConfiguration configuration,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly int _refreshExpiryDays = configuration.GetValue<int>("Jwt:RefreshTokenExpiryDays", 30);

    public async Task<TokenResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var exists = await db.Users.AnyAsync(u => u.Phone == request.Phone, ct);
        if (exists)
            throw new InvalidOperationException("Bu telefon numarası zaten kayıtlı.");

        var user = new User
        {
            Phone = request.Phone,
            FullName = request.FullName,                
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            IsActive = true
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        db.Set<UserRoleEntry>().Add(new UserRoleEntry
        {
            UserId = user.Id,
            Role = UserRole.Passenger
        });
        await db.SaveChangesAsync(ct);

        await db.Entry(user).Collection(u => u.Roles).LoadAsync(ct);

        logger.LogInformation("Yeni kullanıcı kayıt oldu. UserId: {UserId}", user.Id);

        return await IssueTokensAsync(user, ct);
    }

    public async Task<TokenResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Phone == request.Phone, ct);

        if (user is null || user.PasswordHash is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Telefon numarası veya şifre hatalı.");

        if (user.IsBanned)
            throw new UnauthorizedAccessException("Bu hesap yasaklanmıştır.");

        user.LastSeenAt = DateTimeOffset.UtcNow;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Kullanıcı giriş yaptı. UserId: {UserId}", user.Id);

        return await IssueTokensAsync(user, ct);
    }

    public async Task SendOtpAsync(string phone, CancellationToken ct = default)
    {
        var code = Random.Shared.Next(100000, 999999).ToString();
        await otpService.StoreOtpAsync(phone, code, ct);
        await otpService.SendAsync(phone, code, ct);
    }

    public async Task<TokenResponse> VerifyOtpAndLoginAsync(string phone, string code, CancellationToken ct = default)
    {
        var isValid = await otpService.VerifyOtpAsync(phone, code, ct);
        if (!isValid)
            throw new UnauthorizedAccessException("Geçersiz veya süresi dolmuş OTP kodu.");

        var user = await db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Phone == phone, ct);

        if (user is null)
        {
            user = new User
            {
                Phone = phone,
                FullName = phone,
                PhoneVerified = true,
                IsActive = true
            };
            db.Users.Add(user);
            await db.SaveChangesAsync(ct);

            db.Set<UserRoleEntry>().Add(new UserRoleEntry
            {
                UserId = user.Id,
                Role = UserRole.Passenger
            });
        }
        else
        {
            if (user.IsBanned)
                throw new UnauthorizedAccessException("Bu hesap yasaklanmıştır.");

            user.PhoneVerified = true;
            user.LastSeenAt = DateTimeOffset.UtcNow;
            user.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync(ct);

        await db.Entry(user).Collection(u => u.Roles).LoadAsync(ct);

        return await IssueTokensAsync(user, ct);
    }

    public async Task<TokenResponse> RefreshTokenAsync(string refreshToken, CancellationToken ct = default)
    {
        var stored = await db.Set<RefreshToken>()
            .Include(r => r.User)
            .ThenInclude(u => u.Roles)
            .FirstOrDefaultAsync(r => r.Token == refreshToken, ct);

        if (stored is null || !stored.IsActive)
            throw new UnauthorizedAccessException("Geçersiz veya süresi dolmuş refresh token.");

        if (stored.User.IsBanned)
            throw new UnauthorizedAccessException("Bu hesap yasaklanmıştır.");

        stored.RevokedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return await IssueTokensAsync(stored.User, ct);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        var stored = await db.Set<RefreshToken>()
            .FirstOrDefaultAsync(r => r.Token == refreshToken, ct);

        if (stored is not null)
        {
            stored.RevokedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<UserDto?> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        return user is null ? null : MapToDto(user);
    }

    private async Task<TokenResponse> IssueTokensAsync(User user, CancellationToken ct)
    {
        var accessToken = jwtService.GenerateAccessToken(user);
        var rawRefresh = jwtService.GenerateRefreshToken();
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(
            configuration.GetValue<int>("Jwt:AccessTokenExpiryMinutes", 15));

        db.Set<RefreshToken>().Add(new RefreshToken
        {
            Token = rawRefresh,
            UserId = user.Id,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(_refreshExpiryDays)
        });
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Token çifti oluşturuldu. UserId: {UserId}", user.Id);

        return new TokenResponse(accessToken, rawRefresh, expiresAt, MapToDto(user));
    }

    private static UserDto MapToDto(User user) =>
        new(user.Id,
            user.Phone,
            user.FullName,
            user.Email,
            user.ProfilePhoto,
            user.Roles.Select(r => r.Role.ToString()).ToList(),
            user.PhoneVerified);
}
