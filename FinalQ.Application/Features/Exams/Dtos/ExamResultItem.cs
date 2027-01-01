using FinalQ.Application.Generation;
using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

public record ExamResultItem(int Order, QuestionDto Question, string? Answer, bool? IsCorrect,
    string CorrectAnswer, string Explanation, List<QuestionOption> Options, Guid? AttemptId, string? Feedback);
