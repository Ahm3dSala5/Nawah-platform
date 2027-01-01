using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class GroupMessage : BaseEntity
{
    public Guid GroupId { get; set; }
    public Guid UserId { get; set; }
    public required string Text { get; set; }
}
