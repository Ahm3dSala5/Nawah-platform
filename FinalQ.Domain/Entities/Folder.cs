using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class Folder : OwnedEntity
{
    public Guid? ParentId { get; set; }
    public required string Name { get; set; }
}
