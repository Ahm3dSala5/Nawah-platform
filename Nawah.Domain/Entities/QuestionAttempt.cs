using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class QuestionAttempt : OwnedEntity
{
    public Guid QuestionId { get; set; }
    public Guid? ExamId { get; set; }
    public string Answer { get; set; } = "";
    public bool? IsCorrect { get; set; }
    public string? Feedback { get; set; }
}
