using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Auth;

public record LoginRequest(
    string Email,
    string Password,
    string? DeviceName);
