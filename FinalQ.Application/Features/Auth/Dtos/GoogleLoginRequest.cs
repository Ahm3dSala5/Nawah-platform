namespace FinalQ.Application.Auth;

public record GoogleLoginRequest(string IdToken, string? DeviceName);
