using Nawah.Domain.Enums;
using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class UserToken : BaseEntity
{
    public Guid UserId { get; set; }
    public UserTokenPurpose Purpose { get; set; }
    public required string TokenHash { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
