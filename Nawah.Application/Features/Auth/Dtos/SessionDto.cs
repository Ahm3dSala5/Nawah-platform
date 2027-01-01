using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Auth;

public record SessionDto(Guid Id, string? DeviceName, DateTime CreatedAt, DateTime ExpiresAt);
