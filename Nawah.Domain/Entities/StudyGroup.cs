using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class StudyGroup : OwnedEntity
{
    public required string Name { get; set; }
    public required string InviteCode { get; set; }
}
