using System.ComponentModel.DataAnnotations;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Application.Generation;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

public record AnswerRequest([Required, StringLength(5000)] string Answer);
public record SelfGradeRequest(bool IsCorrect);
public record ReportRequest([Required, StringLength(500)] string Reason);

// IsCorrect is null for written answers, which the student grades against the model answer.
public record AnswerResult(Guid AttemptId, bool? IsCorrect, string CorrectAnswer, string Explanation,
    List<QuestionOption> Options, int SlideNumber);

public class PracticeService(IUnitOfWork uow)
{
    public static bool? Grade(Question q, string answer) =>
        q.Type is QuestionType.ShortAnswer or QuestionType.Essay
            ? null
            : string.Equals(q.CorrectAnswer.Trim(), answer.Trim(), StringComparison.OrdinalIgnoreCase);

    public async Task<AnswerResult> AnswerAsync(Guid userId, Guid questionId, AnswerRequest r, CancellationToken ct)
    {
        var q = await uow.GetOwnedAsync<Question>(userId, questionId, ct);
        var attempt = new QuestionAttempt
        {
            OwnerId = userId, QuestionId = q.Id, Answer = r.Answer, IsCorrect = Grade(q, r.Answer)
        };
        await uow.CreateAsync(attempt, ct);
        var slide = await uow.GetOwnedAsync<Slide>(userId, q.SlideId, ct);
        return new AnswerResult(attempt.Id, attempt.IsCorrect, q.CorrectAnswer, q.Explanation,
            Json.Options(q.OptionsJson), slide.Number);
    }

    public async Task SelfGradeAsync(Guid userId, Guid attemptId, SelfGradeRequest r, CancellationToken ct)
    {
        var attempt = await uow.GetOwnedAsync<QuestionAttempt>(userId, attemptId, ct);
        var question = await uow.GetOwnedAsync<Question>(userId, attempt.QuestionId, ct);
        if (question.Type is not (QuestionType.ShortAnswer or QuestionType.Essay))
            throw AppException.Invalid("Only written answers can be self-graded.");
        attempt.IsCorrect = r.IsCorrect;
        await uow.SaveChangesAsync(ct);
    }

    public async Task ReportAsync(Guid userId, Guid questionId, ReportRequest r, CancellationToken ct)
    {
        var question = await uow.GetOwnedAsync<Question>(userId, questionId, ct);
        question.ReportReason = r.Reason.Trim();
        await uow.SaveChangesAsync(ct);
    }
}
