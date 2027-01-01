using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class ChatMessage : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public required string Role { get; set; }
    public required string Content { get; set; }
}
