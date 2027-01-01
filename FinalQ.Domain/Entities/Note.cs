using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class Note : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public Guid? SlideId { get; set; }
    public Guid? QuestionId { get; set; }
    public required string Title { get; set; }
    public string Body { get; set; } = "";
}
