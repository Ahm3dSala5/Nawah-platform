
namespace Nawah.Domain.Common;

public abstract class OwnedEntity : BaseEntity
{
    public Guid OwnerId { get; set; }
}
