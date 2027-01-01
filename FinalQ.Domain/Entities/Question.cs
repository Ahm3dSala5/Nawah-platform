using FinalQ.Domain.Enums;
using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class Question : OwnedEntity
{
    public Guid LectureId { get; set; }
    public Guid SlideId { get; set; }
    public QuestionType Type { get; set; }
    public Difficulty Difficulty { get; set; }
    public required string Text { get; set; }
    public string OptionsJson { get; set; } = "[]";
    public required string CorrectAnswer { get; set; }
    public string Explanation { get; set; } = "";
    public string Topic { get; set; } = "";
    public string? ReportReason { get; set; }
}
