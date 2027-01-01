using FinalQ.Domain.Entities;
using FinalQ.Domain.Common;

namespace FinalQ.Application.Abstractions;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateAccessToken(User user);
    string CreateSecret();
    string CreateCode(); // six digits, for email confirmation
    string HashSecret(string secret);
}
