using FinalQ.Application.Abstractions;
using FinalQ.Application.Common;
using FinalQ.Application.Generation;
using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

public class PracticeService(IUnitOfWork uow, GradingService grading)
{
    public async Task<AnswerResult> AnswerAsync(Guid userId, Guid questionId, AnswerRequest r, CancellationToken ct)
    {
        var q = await uow.GetOwnedAsync<Question>(userId, questionId, ct);
        var grade = await grading.GradeAsync(q, r.Answer, ct);
        var attempt = new QuestionAttempt
        {
            OwnerId = userId, QuestionId = q.Id, Answer = r.Answer,
            IsCorrect = grade.IsCorrect, Feedback = grade.Feedback
        };
        await uow.CreateAsync(attempt, ct);
        var slide = await uow.GetOwnedAsync<Slide>(userId, q.SlideId, ct);
        return new AnswerResult(attempt.Id, attempt.IsCorrect, q.CorrectAnswer, q.Explanation,
            Json.Options(q.OptionsJson), slide.Number, attempt.Feedback);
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
