using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

public record ExamSummary(Guid Id, string Title, ExamStatus Status, int? DurationMinutes, DateTime? StartedAt,
    DateTime? SubmittedAt, DateTime CreatedAt);
