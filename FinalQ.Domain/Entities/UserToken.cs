using FinalQ.Domain.Enums;
using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class UserToken : BaseEntity
{
    public Guid UserId { get; set; }
    public UserTokenPurpose Purpose { get; set; }
    public required string TokenHash { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
