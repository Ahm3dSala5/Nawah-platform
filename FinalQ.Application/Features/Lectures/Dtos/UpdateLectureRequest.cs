using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Lectures;

public record UpdateLectureRequest(
    string? Title,
    Guid? FolderId,
    bool? MoveToRoot,
    string? Tags,
    bool? IsFavorite,
    bool? IsArchived);
