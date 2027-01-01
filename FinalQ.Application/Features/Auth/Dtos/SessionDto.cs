using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Auth;

public record SessionDto(Guid Id, string? DeviceName, DateTime CreatedAt, DateTime ExpiresAt);
