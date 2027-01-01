using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Auth;

public record VerifyEmailRequest(string Token);
