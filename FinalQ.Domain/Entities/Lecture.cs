using FinalQ.Domain.Enums;
using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class Lecture : OwnedEntity
{
    public Guid? FolderId { get; set; }
    public required string Title { get; set; }
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public required string StorageKey { get; set; }
    public MaterialStatus Status { get; set; } = MaterialStatus.Uploaded;
    public int SlideCount { get; set; }
    public string Tags { get; set; } = "";
    public bool IsFavorite { get; set; }
    public bool IsArchived { get; set; }
}
