using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Study;

public record GeneratePlanRequest(
    List<Guid> LectureIds,
    DateOnly StartDate,
    DateOnly ExamDate,
    int SlidesPerDay = 40,
    List<DayOfWeek>? RestDays = null);
