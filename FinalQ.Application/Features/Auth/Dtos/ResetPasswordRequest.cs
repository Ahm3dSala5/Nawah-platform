using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Auth;

public record ResetPasswordRequest(
    string Token,
    string NewPassword);
