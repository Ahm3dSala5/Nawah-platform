using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Study;

public record PlanTaskRequest(
    string Title,
    PlanTaskKind Kind,
    DateOnly DueDate,
    Guid? LectureId,
    bool Done = false);
