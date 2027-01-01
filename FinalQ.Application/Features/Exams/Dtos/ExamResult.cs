using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

public record ExamResult(ExamSummary Exam, int Correct, int Wrong, int AwaitingSelfGrade,
    List<string> WeakTopics, List<ExamResultItem> Items);
