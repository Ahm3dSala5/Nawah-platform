using Nawah.Domain.Enums;
using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class PlanTask : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public required string Title { get; set; }
    public PlanTaskKind Kind { get; set; }
    public DateOnly DueDate { get; set; }
    public DateTime? DoneAt { get; set; }
}
