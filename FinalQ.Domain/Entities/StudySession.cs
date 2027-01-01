using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class StudySession : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
    public int Minutes { get; set; }
}
