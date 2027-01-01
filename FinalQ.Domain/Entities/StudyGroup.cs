using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class StudyGroup : OwnedEntity
{
    public required string Name { get; set; }
    public required string InviteCode { get; set; }
}
