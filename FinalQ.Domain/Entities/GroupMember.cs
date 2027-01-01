using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class GroupMember : BaseEntity
{
    public Guid GroupId { get; set; }
    public Guid UserId { get; set; }
}
