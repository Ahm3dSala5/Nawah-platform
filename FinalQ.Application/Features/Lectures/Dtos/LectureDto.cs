using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Lectures;

public record LectureDto(Guid Id, Guid? FolderId, string Title, string FileName, long SizeBytes,
    MaterialStatus Status, int SlideCount, string Tags, bool IsFavorite, bool IsArchived, DateTime CreatedAt)
{
    public static LectureDto From(Lecture l) => new(l.Id, l.FolderId, l.Title, l.FileName, l.SizeBytes,
        l.Status, l.SlideCount, l.Tags, l.IsFavorite, l.IsArchived, l.CreatedAt);
}
