using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class ChatMessage : OwnedEntity
{
    public Guid? LectureId { get; set; }
    public required string Role { get; set; }
    public required string Content { get; set; }
}
