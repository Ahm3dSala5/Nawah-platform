using Microsoft.EntityFrameworkCore;
using FinalQ.Application.Abstractions;
using FinalQ.Application.Common;
using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Auth;

public class AuthService(IUnitOfWork uow, IPasswordService passwords, ITokenService tokens, IEmailSender email,
    IGoogleTokenVerifier google, AppOptions app)
{
    private const int MaxFailedLogins = 5;

    private static string Normalize(string value) => value.Trim().ToLowerInvariant();

    public async Task RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var address = Normalize(request.Email);
        var users = uow.Repository<User>();
        if (await users.Query().AnyAsync(u => u.Email == address, ct))
            throw AppException.Conflict("Email is already registered.");

        var countryId = await uow.Repository<University>().Query()
            .Where(u => u.Id == request.UniversityId && u.IsApproved)
            .Select(u => (Guid?)u.CountryId).FirstOrDefaultAsync(ct)
            ?? throw AppException.Invalid("Choose a university from the list.");
        if (!await uow.Repository<Faculty>().Query()
                .AnyAsync(f => f.Id == request.FacultyId && f.UniversityId == request.UniversityId, ct))
            throw AppException.Invalid("Faculty does not belong to the selected university.");

        var user = new User { FullName = request.FullName.Trim(), Email = address };
        user.PasswordHash = passwords.Hash(user, request.Password);
        await users.AddAsync(user, ct);
        await uow.Repository<StudentProfile>().AddAsync(new StudentProfile
        {
            UserId = user.Id, CountryId = countryId,
            UniversityId = request.UniversityId, FacultyId = request.FacultyId
        }, ct);
        await SendTokenAsync(user, UserTokenPurpose.EmailVerification, TimeSpan.FromDays(2), ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var address = Normalize(request.Email);
        var user = await uow.Repository<User>().Query().FirstOrDefaultAsync(u => u.Email == address, ct)
            ?? throw AppException.Unauthorized("Invalid email or password.");

        if (user.LockedUntil > DateTime.UtcNow)
            throw AppException.Unauthorized("Too many attempts. Try again later.");

        if (!passwords.Verify(user, request.Password))
        {
            if (++user.FailedLoginCount >= MaxFailedLogins)
            {
                user.LockedUntil = DateTime.UtcNow.AddMinutes(15);
                user.FailedLoginCount = 0;
            }
            await uow.SaveChangesAsync(ct);
            throw AppException.Unauthorized("Invalid email or password.");
        }

        if (user.EmailConfirmedAt is null)
            throw new AppException(403, "email_not_confirmed", "Verify your email first.");

        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        return await IssueAsync(user, request.DeviceName, ct);
    }

    public async Task<AuthResponse> GoogleLoginAsync(GoogleLoginRequest request, CancellationToken ct)
    {
        var identity = await google.VerifyAsync(request.IdToken, ct)
            ?? throw AppException.Unauthorized("Google sign-in failed.");
        var address = Normalize(identity.Email);
        var users = uow.Repository<User>();
        var user = await users.Query().FirstOrDefaultAsync(u => u.Email == address, ct);
        if (user is null)
        {
            var name = identity.Name.Length > 100 ? identity.Name[..100] : identity.Name;
            user = new User { FullName = name, Email = address, EmailConfirmedAt = DateTime.UtcNow };
            await users.AddAsync(user, ct);
            await uow.Repository<StudentProfile>().AddAsync(new StudentProfile { UserId = user.Id }, ct);
        }
        else if (user.EmailConfirmedAt is null)
        {
            // Whoever registered this address never proved they own it, so their password is discarded.
            user.PasswordHash = "";
            user.EmailConfirmedAt = DateTime.UtcNow;
            await RevokeAllAsync(user.Id, ct);
        }
        return await IssueAsync(user, request.DeviceName, ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct)
    {
        var hash = tokens.HashSecret(request.RefreshToken);
        var current = await uow.Repository<RefreshToken>().Query().FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw AppException.Unauthorized("Invalid refresh token.");

        // A revoked token being replayed suggests theft, so end every session.
        if (current.RevokedAt is not null)
        {
            await RevokeAllAsync(current.UserId, ct);
            await uow.SaveChangesAsync(ct);
            throw AppException.Unauthorized("Invalid refresh token.");
        }
        if (current.ExpiresAt <= DateTime.UtcNow)
            throw AppException.Unauthorized("Session expired.");

        var user = await uow.Repository<User>().GetByIdAsync(current.UserId, ct)
            ?? throw AppException.Unauthorized("Invalid refresh token.");
        current.RevokedAt = DateTime.UtcNow;
        return await IssueAsync(user, current.DeviceName, ct);
    }

    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct)
    {
        var user = await ConsumeTokenAsync(request.Token, UserTokenPurpose.EmailVerification, ct);
        user.EmailConfirmedAt ??= DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);
    }

    public async Task ResendVerificationAsync(EmailRequest request, CancellationToken ct)
    {
        var address = Normalize(request.Email);
        var user = await uow.Repository<User>().Query().FirstOrDefaultAsync(u => u.Email == address, ct);
        if (user is { EmailConfirmedAt: null })
            await SendTokenAsync(user, UserTokenPurpose.EmailVerification, TimeSpan.FromDays(2), ct);
    }

    // Returns silently for unknown emails so accounts cannot be enumerated.
    public async Task ForgotPasswordAsync(EmailRequest request, CancellationToken ct)
    {
        var address = Normalize(request.Email);
        var user = await uow.Repository<User>().Query().FirstOrDefaultAsync(u => u.Email == address, ct);
        if (user is not null)
            await SendTokenAsync(user, UserTokenPurpose.PasswordReset, TimeSpan.FromHours(1), ct);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        var user = await ConsumeTokenAsync(request.Token, UserTokenPurpose.PasswordReset, ct);
        user.PasswordHash = passwords.Hash(user, request.NewPassword);
        user.EmailConfirmedAt ??= DateTime.UtcNow;
        user.LockedUntil = null;
        user.FailedLoginCount = 0;
        await RevokeAllAsync(user.Id, ct);
        await uow.SaveChangesAsync(ct);
    }

    public async Task<List<SessionDto>> SessionsAsync(Guid userId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return await uow.Repository<RefreshToken>().Query()
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new SessionDto(t.Id, t.DeviceName, t.CreatedAt, t.ExpiresAt))
            .ToListAsync(ct);
    }

    public async Task RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken ct)
    {
        var session = await uow.Repository<RefreshToken>().Query()
            .FirstOrDefaultAsync(t => t.Id == sessionId && t.UserId == userId, ct)
            ?? throw AppException.NotFound("Session");
        session.RevokedAt ??= DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);
    }

    private async Task<AuthResponse> IssueAsync(User user, string? device, CancellationToken ct)
    {
        var refresh = tokens.CreateSecret();
        await uow.Repository<RefreshToken>().AddAsync(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokens.HashSecret(refresh),
            DeviceName = device,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        }, ct);
        await uow.SaveChangesAsync(ct);
        var (access, expires) = tokens.CreateAccessToken(user);
        return new AuthResponse(access, expires, refresh);
    }

    private async Task SendTokenAsync(User user, UserTokenPurpose purpose, TimeSpan life, CancellationToken ct)
    {
        var secret = tokens.CreateSecret();
        await uow.Repository<UserToken>().AddAsync(new UserToken
        {
            UserId = user.Id,
            Purpose = purpose,
            TokenHash = tokens.HashSecret(secret),
            ExpiresAt = DateTime.UtcNow.Add(life)
        }, ct);
        await uow.SaveChangesAsync(ct);
        var (subject, action) = purpose == UserTokenPurpose.EmailVerification
            ? ("Verify your email", "verify")
            : ("Reset your password", "reset");
        await email.SendAsync(user.Email, $"FinalQ: {subject}",
            $"{subject}: {app.BaseUrl.TrimEnd('/')}/#{action}={secret}", ct);
    }

    private async Task<User> ConsumeTokenAsync(string secret, UserTokenPurpose purpose, CancellationToken ct)
    {
        var hash = tokens.HashSecret(secret);
        var token = await uow.Repository<UserToken>().Query()
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.Purpose == purpose, ct);
        if (token is null || token.UsedAt is not null || token.ExpiresAt <= DateTime.UtcNow)
            throw AppException.Invalid("Invalid or expired token.");
        token.UsedAt = DateTime.UtcNow;
        return await uow.Repository<User>().GetByIdAsync(token.UserId, ct)
            ?? throw AppException.NotFound("User");
    }

    private async Task RevokeAllAsync(Guid userId, CancellationToken ct)
    {
        var active = await uow.Repository<RefreshToken>().Query()
            .Where(t => t.UserId == userId && t.RevokedAt == null).ToListAsync(ct);
        foreach (var token in active) token.RevokedAt = DateTime.UtcNow;
    }
}
