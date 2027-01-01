using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Auth;

public record ResetPasswordRequest(
    string Token,
    string NewPassword);
