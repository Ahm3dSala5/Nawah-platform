using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

// IsCorrect is null for written answers, which the student grades against the model answer.
public record AnswerResult(Guid AttemptId, bool? IsCorrect, string CorrectAnswer, string Explanation,
    List<QuestionOption> Options, int SlideNumber, string? Feedback);
