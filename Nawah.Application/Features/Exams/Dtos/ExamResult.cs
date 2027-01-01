using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

public record ExamResult(ExamSummary Exam, int Correct, int Wrong, int AwaitingSelfGrade,
    List<string> WeakTopics, List<ExamResultItem> Items);
