using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

// IsCorrect is null for written answers, which the student grades against the model answer.
public record AnswerResult(Guid AttemptId, bool? IsCorrect, string CorrectAnswer, string Explanation,
    List<QuestionOption> Options, int SlideNumber, string? Feedback);
