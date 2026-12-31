using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Nawah.Application.Abstractions;
using Nawah.Domain.Entities;

namespace Nawah.Infrastructure.Services;

public class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(User user, string password) =>
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}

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

    public string HashSecret(string secret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
}

// Placeholder until an email provider is chosen. Secrets are logged in Development only.
public class LogEmailSender(ILogger<LogEmailSender> logger, IHostEnvironment env) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        if (env.IsDevelopment())
            logger.LogInformation("Email to {To}: {Subject}: {Body}", to, subject, body);
        else
            logger.LogWarning("No email provider configured; '{Subject}' was not sent.", subject);
        return Task.CompletedTask;
    }
}

public class LocalFileStorage(IConfiguration config, IHostEnvironment env) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(
        Path.Combine(env.ContentRootPath, config["Storage:Path"] ?? "App_Data/uploads"));

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_root);
        var key = $"{Guid.NewGuid():N}{extension}";
        await using var file = File.Create(Path.Combine(_root, key));
        await content.CopyToAsync(file, ct);
        return key;
    }

    public Stream OpenRead(string key) => File.OpenRead(Path.Combine(_root, Path.GetFileName(key)));

    public void Delete(string key) => File.Delete(Path.Combine(_root, Path.GetFileName(key)));
}
