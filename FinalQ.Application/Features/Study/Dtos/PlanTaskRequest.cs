using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Study;

public record PlanTaskRequest(
    string Title,
    PlanTaskKind Kind,
    DateOnly DueDate,
    Guid? LectureId,
    bool Done = false);
