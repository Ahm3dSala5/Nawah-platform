using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class User : BaseEntity
{
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public DateTime? EmailConfirmedAt { get; set; }
    public bool IsAdmin { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTime? LockedUntil { get; set; }
}
