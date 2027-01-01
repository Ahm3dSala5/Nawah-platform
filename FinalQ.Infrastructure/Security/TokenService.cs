using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using FinalQ.Application.Abstractions;
using FinalQ.Domain.Entities;

namespace FinalQ.Infrastructure.Security;

public class TokenService(IConfiguration config) : ITokenService
{
    public (string Token, DateTime ExpiresAt) CreateAccessToken(User user)
    {
        var expires = DateTime.UtcNow.AddMinutes(15);
        var claims = new List<Claim> { new("sub", user.Id.ToString()), new("email", user.Email) };
        if (user.IsAdmin) claims.Add(new Claim("role", "admin"));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var token = new JwtSecurityToken(config["Jwt:Issuer"], config["Jwt:Audience"], claims,
            expires: expires, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public string CreateSecret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public string CreateCode() => RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");

    public string HashSecret(string secret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
}
