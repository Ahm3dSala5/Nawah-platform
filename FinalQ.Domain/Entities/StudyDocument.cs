using FinalQ.Domain.Enums;
using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class StudyDocument : OwnedEntity
{
    public Guid LectureId { get; set; }
    public DocumentKind Kind { get; set; }
    public required string Language { get; set; }
    public required string Content { get; set; }
}
