using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class Flashcard : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public Guid? SlideId { get; set; }
    public required string Front { get; set; }
    public required string Back { get; set; }
    public bool IsHard { get; set; }
    public double Ease { get; set; } = 2.5;
    public int IntervalDays { get; set; }
    public int Repetitions { get; set; }
    public DateTime DueAt { get; set; } = DateTime.UtcNow;
}
