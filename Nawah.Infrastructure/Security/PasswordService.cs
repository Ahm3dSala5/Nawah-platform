using Microsoft.AspNetCore.Identity;
using Nawah.Application.Abstractions;
using Nawah.Domain.Entities;

namespace Nawah.Infrastructure.Security;

public class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    // Accounts created with Google have no password hash.
    public bool Verify(User user, string password) => user.PasswordHash.Length > 0 &&
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
