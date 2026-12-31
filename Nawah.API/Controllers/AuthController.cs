using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nawah.Application.Auth;

namespace Nawah.API.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest r, CancellationToken ct)
    {
        await auth.RegisterAsync(r, ct);
        return Accepted();
    }

    [HttpPost("login")]
    public Task<AuthResponse> Login(LoginRequest r, CancellationToken ct) => auth.LoginAsync(r, ct);

    [HttpPost("refresh")]
    public Task<AuthResponse> Refresh(RefreshRequest r, CancellationToken ct) => auth.RefreshAsync(r, ct);

    [HttpPost("verify-email")]
    public async Task<IActionResult> Verify(VerifyEmailRequest r, CancellationToken ct)
    {
        await auth.VerifyEmailAsync(r, ct);
        return NoContent();
    }

    [HttpPost("resend-verification")]
    public async Task<IActionResult> Resend(EmailRequest r, CancellationToken ct)
    {
        await auth.ResendVerificationAsync(r, ct);
        return Accepted();
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> Forgot(EmailRequest r, CancellationToken ct)
    {
        await auth.ForgotPasswordAsync(r, ct);
        return Accepted();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> Reset(ResetPasswordRequest r, CancellationToken ct)
    {
        await auth.ResetPasswordAsync(r, ct);
        return NoContent();
    }

    [Authorize, HttpGet("sessions")]
    public Task<List<SessionDto>> Sessions(CancellationToken ct) => auth.SessionsAsync(User.Id(), ct);

    [Authorize, HttpDelete("sessions/{id:guid}")]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
    {
        await auth.RevokeSessionAsync(User.Id(), id, ct);
        return NoContent();
    }
}
