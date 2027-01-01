using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Lectures;

public record UpdateLectureRequest(
    string? Title,
    Guid? FolderId,
    bool? MoveToRoot,
    string? Tags,
    bool? IsFavorite,
    bool? IsArchived);
