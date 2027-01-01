using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class ExamQuestion : OwnedEntity
{
    public Guid ExamId { get; set; }
    public Guid QuestionId { get; set; }
    public int Order { get; set; }
    public string? Answer { get; set; }
    public bool IsFlagged { get; set; }
}
