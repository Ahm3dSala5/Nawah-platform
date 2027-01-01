using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Study;

public record GeneratePlanRequest(
    List<Guid> LectureIds,
    DateOnly StartDate,
    DateOnly ExamDate,
    int SlidesPerDay = 40,
    List<DayOfWeek>? RestDays = null);
