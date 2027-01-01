using Nawah.Domain.Enums;
using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class StudyDocument : OwnedEntity
{
    public Guid LectureId { get; set; }
    public DocumentKind Kind { get; set; }
    public required string Language { get; set; }
    public required string Content { get; set; }
}
