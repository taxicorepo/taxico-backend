using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taxico.Common;
using Taxico.DTOs.Auth;
using Taxico.Services.Interfaces;

namespace Taxico.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService, ICurrentUserService currentUser) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> Register(RegisterRequest request)
    {
        var result = await authService.RegisterAsync(request);
        return Ok(ApiResponse<TokenResponse>.Ok(result, "Kayıt başarılı."));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);
        return Ok(ApiResponse<TokenResponse>.Ok(result, "Giriş başarılı."));
    }

    [HttpPost("send-otp")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse>> SendOtp(SendOtpRequest request, CancellationToken ct)
    {
        await authService.SendOtpAsync(request.Phone, ct);
        return Ok(ApiResponse.Ok("OTP gönderildi."));
    }

    [HttpPost("verify-otp")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> VerifyOtp(VerifyOtpRequest request, CancellationToken ct)
    {
        var result = await authService.VerifyOtpAndLoginAsync(request.Phone, request.Code, ct);
        return Ok(ApiResponse<TokenResponse>.Ok(result, "Giriş başarılı."));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> Refresh(RefreshTokenRequest request, CancellationToken ct)
    {
        var result = await authService.RefreshTokenAsync(request.RefreshToken, ct);
        return Ok(ApiResponse<TokenResponse>.Ok(result));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse>> Logout(RefreshTokenRequest request, CancellationToken ct)
    {
        await authService.LogoutAsync(request.RefreshToken, ct);
        return Ok(ApiResponse.Ok("Çıkış yapıldı."));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserDto>>> Me(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return Unauthorized(ApiResponse.Fail("Kullanıcı kimliği bulunamadı."));

        var user = await authService.GetCurrentUserAsync(userId.Value, ct);
        return user is null
            ? NotFound(ApiResponse.Fail("Kullanıcı bulunamadı."))
            : Ok(ApiResponse<UserDto>.Ok(user));
    }
}
