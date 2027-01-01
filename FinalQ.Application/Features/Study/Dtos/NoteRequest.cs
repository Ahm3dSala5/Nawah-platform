using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Study;

public record NoteRequest(
    string Title,
    string? Body,
    Guid? LectureId, Guid? SlideId, Guid? QuestionId);
