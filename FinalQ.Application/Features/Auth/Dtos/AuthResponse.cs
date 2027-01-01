using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Auth;

public record AuthResponse(string AccessToken, DateTime ExpiresAt, string RefreshToken);
