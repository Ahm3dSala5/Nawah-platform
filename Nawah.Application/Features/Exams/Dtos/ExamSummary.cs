using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

public record ExamSummary(Guid Id, string Title, ExamStatus Status, int? DurationMinutes, DateTime? StartedAt,
    DateTime? SubmittedAt, DateTime CreatedAt);
