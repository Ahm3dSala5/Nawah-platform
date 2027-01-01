namespace FinalQ.Application.Auth;

public record VerifyEmailRequest(
    string Email,
    string Code,
    string? DeviceName);
