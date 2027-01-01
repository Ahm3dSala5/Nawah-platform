using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Auth;

public record RegisterRequest(
    string FullName,
    string Email,
    string Password);
