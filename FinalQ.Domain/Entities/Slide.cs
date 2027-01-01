using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class Slide : OwnedEntity
{
    public Guid LectureId { get; set; }
    public int Number { get; set; }
    public string Text { get; set; } = "";
    public string StudentHighlight { get; set; } = "";
}
