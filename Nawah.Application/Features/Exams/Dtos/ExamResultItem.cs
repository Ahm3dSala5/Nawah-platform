using Nawah.Application.Generation;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

public record ExamResultItem(int Order, QuestionDto Question, string? Answer, bool? IsCorrect,
    string CorrectAnswer, string Explanation, List<QuestionOption> Options, Guid? AttemptId, string? Feedback);
