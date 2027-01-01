using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Study;

public record NoteRequest(
    string Title,
    string? Body,
    Guid? LectureId, Guid? SlideId, Guid? QuestionId);
