using FinalQ.Domain.Enums;
using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class Exam : OwnedEntity
{
    public required string Title { get; set; }
    public ExamStatus Status { get; set; }
    public int? DurationMinutes { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
}
