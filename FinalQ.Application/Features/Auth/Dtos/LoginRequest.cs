using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Auth;

public record LoginRequest(
    string Email,
    string Password,
    string? DeviceName);
