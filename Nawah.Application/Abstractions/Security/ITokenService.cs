using Nawah.Domain.Entities;
using Nawah.Domain.Common;

namespace Nawah.Application.Abstractions;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateAccessToken(User user);
