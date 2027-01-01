namespace FinalQ.Application.Abstractions;

public record GoogleUser(string Email, string Name);

public interface IGoogleTokenVerifier
{
    // Returns null when the token is invalid or was not issued for this application.
    Task<GoogleUser?> VerifyAsync(string idToken, CancellationToken ct = default);
}
