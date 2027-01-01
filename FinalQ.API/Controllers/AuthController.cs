using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using FinalQ.API.Extensions;
using FinalQ.Application.Auth;

namespace FinalQ.API.Controllers;

[ApiController]
[Route("api")]
[EnableRateLimiting("auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("auth/login")]
    public Task<AuthResponse> Login(LoginRequest r, CancellationToken ct) =>
        auth.LoginAsync(r, ct);

    [HttpPost("auth/google")]
    public Task<AuthResponse> Google(GoogleLoginRequest r, CancellationToken ct) =>
        auth.GoogleLoginAsync(r, ct);

    [HttpPost("auth/refresh")]
    public Task<AuthResponse> Refresh(RefreshRequest r, CancellationToken ct) =>
        auth.RefreshAsync(r, ct);

    [HttpPost("auth/register")]
    public async Task<IActionResult> Register(RegisterRequest r, CancellationToken ct)
    {
        await auth.RegisterAsync(r, ct);
        return Accepted();
    }

    [HttpPost("auth/verify-email")]
    public async Task<IActionResult> Verify(VerifyEmailRequest r, CancellationToken ct)
    {
        await auth.VerifyEmailAsync(r, ct);
        return NoContent();
    }

    [HttpPost("auth/resend-verification")]
    public async Task<IActionResult> Resend(EmailRequest r, CancellationToken ct)
    {
        await auth.ResendVerificationAsync(r, ct);
        return Accepted();
    }

    [HttpPost("auth/forgot-password")]
    public async Task<IActionResult> Forgot(EmailRequest r, CancellationToken ct)
    {
        await auth.ForgotPasswordAsync(r, ct);
        return Accepted();
    }

    [HttpPost("auth/reset-password")]
    public async Task<IActionResult> Reset(ResetPasswordRequest r, CancellationToken ct)
    {
        await auth.ResetPasswordAsync(r, ct);
        return NoContent();
    }

    [Authorize]
    [HttpGet("auth/sessions")]
    public Task<List<SessionDto>> Sessions(CancellationToken ct) =>
        auth.SessionsAsync(User.Id(), ct);

    [Authorize]
    [HttpDelete("auth/sessions/{id:guid}")]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
    {
        await auth.RevokeSessionAsync(User.Id(), id, ct);
        return NoContent();
    }
}
