using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Auth;

public record AuthResponse(string AccessToken, DateTime ExpiresAt, string RefreshToken);
