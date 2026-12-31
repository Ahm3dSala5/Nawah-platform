using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Application.Generation;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Exams;

// Choose lectures, a folder, or neither to cover everything uploaded.
public record CreateExamRequest(
    [Required, StringLength(150)] string Title,
    List<Guid>? LectureIds,
    Guid? FolderId,
    List<QuestionType>? Types,
    Difficulty? Difficulty,
    [RegularExpression("ar|en")] string? Language,
    [Range(1, 100)] int Count = 20,
    [Range(1, 300)] int? DurationMinutes = null);

public record CreateExamResult(Guid ExamId, Guid JobId);
public record ExamSummary(Guid Id, string Title, ExamStatus Status, int? DurationMinutes, DateTime? StartedAt,
    DateTime? SubmittedAt, DateTime CreatedAt);
public record ExamItem(int Order, QuestionDto Question, string? Answer, bool IsFlagged);
public record ExamView(ExamSummary Exam, List<ExamItem> Items);
public record ExamAnswerRequest([StringLength(5000)] string? Answer, bool? IsFlagged);
public record ExamResultItem(int Order, QuestionDto Question, string? Answer, bool? IsCorrect,
    string CorrectAnswer, string Explanation, List<QuestionOption> Options, Guid? AttemptId);
public record ExamResult(ExamSummary Exam, int Correct, int Wrong, int AwaitingSelfGrade,
    List<string> WeakTopics, List<ExamResultItem> Items);

public class ExamService(IUnitOfWork uow, JobService jobs)
{
    public async Task<CreateExamResult> CreateAsync(Guid userId, CreateExamRequest r, CancellationToken ct)
    {
        var query = uow.Owned<Lecture>(userId).Where(l => l.Status == MaterialStatus.Ready && !l.IsArchived);
        if (r.LectureIds is { Count: > 0 } ids) query = query.Where(l => ids.Contains(l.Id));
        else if (r.FolderId is { } folder) query = query.Where(l => l.FolderId == folder);
        var lectureIds = await query.Select(l => l.Id).ToListAsync(ct);
        if (lectureIds.Count == 0) throw AppException.Invalid("No processed lectures match this selection.");
        if (r.LectureIds is { Count: > 0 } wanted && wanted.Distinct().Count() != lectureIds.Count)
            throw AppException.Invalid("Some lectures are missing or still processing.");

        var profile = await uow.Repository<StudentProfile>().Query().FirstOrDefaultAsync(p => p.UserId == userId, ct);
        var spec = r with
        {
            LectureIds = lectureIds,
            Types = r.Types is { Count: > 0 } ? r.Types : [QuestionType.MultipleChoice, QuestionType.TrueFalse],
            Difficulty = r.Difficulty ?? profile?.Difficulty ?? Difficulty.Mixed,
            Language = r.Language ?? profile?.QuestionLanguage ?? "en"
        };

        await jobs.EnsureCapacityAsync(userId, ct);
        var examId = await uow.CreateAsync(new Exam
        {
            OwnerId = userId, Title = r.Title.Trim(), DurationMinutes = r.DurationMinutes
        }, ct);
        var jobId = await jobs.StartAsync(userId, JobType.Exam, examId, spec, ct);
        return new CreateExamResult(examId, jobId);
    }

    public async Task<List<ExamSummary>> ListAsync(Guid userId, CancellationToken ct)
    {
        var exams = await uow.Owned<Exam>(userId).OrderByDescending(e => e.CreatedAt).ToListAsync(ct);
        return exams.Select(Summary).ToList();
    }

    public async Task<ExamView> StartAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var exam = await uow.GetOwnedAsync<Exam>(userId, id, ct);
        if (exam.Status == ExamStatus.Ready)
        {
            exam.Status = ExamStatus.InProgress;
            exam.StartedAt = DateTime.UtcNow;
            await uow.SaveChangesAsync(ct);
        }
        if (exam.Status != ExamStatus.InProgress) throw AppException.Conflict($"Exam is {exam.Status}.");
        var rows = await RowsAsync(userId, id, ct);
        return new ExamView(Summary(exam),
            rows.Select(x => new ExamItem(x.Item.Order, x.Dto, x.Item.Answer, x.Item.IsFlagged)).ToList());
    }

    public async Task AnswerAsync(Guid userId, Guid id, Guid questionId, ExamAnswerRequest r, CancellationToken ct)
    {
        var exam = await uow.GetOwnedAsync<Exam>(userId, id, ct);
        if (exam.Status != ExamStatus.InProgress) throw AppException.Conflict("Exam is not in progress.");
        // One minute of grace for slow connections.
        if (exam.DurationMinutes is { } minutes && DateTime.UtcNow > exam.StartedAt!.Value.AddMinutes(minutes + 1))
            throw AppException.Conflict("Time is up. Submit the exam.");
        var item = await uow.Owned<ExamQuestion>(userId)
            .FirstOrDefaultAsync(q => q.ExamId == id && q.QuestionId == questionId, ct)
            ?? throw AppException.NotFound("Question");
        item.Answer = r.Answer ?? item.Answer;
        item.IsFlagged = r.IsFlagged ?? item.IsFlagged;
        await uow.SaveChangesAsync(ct);
    }

    public async Task<ExamResult> SubmitAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var exam = await uow.GetOwnedAsync<Exam>(userId, id, ct);
        if (exam.Status != ExamStatus.InProgress) throw AppException.Conflict("Exam is not in progress.");
        foreach (var (item, question, _) in await RowsAsync(userId, id, ct))
            await uow.Repository<QuestionAttempt>().AddAsync(new QuestionAttempt
            {
                OwnerId = userId, ExamId = id, QuestionId = question.Id, Answer = item.Answer ?? "",
                IsCorrect = string.IsNullOrWhiteSpace(item.Answer) ? false : PracticeService.Grade(question, item.Answer)
            }, ct);
        exam.Status = ExamStatus.Submitted;
        exam.SubmittedAt = DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);
        return await ResultAsync(userId, id, ct);
    }

    public async Task<ExamResult> ResultAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var exam = await uow.GetOwnedAsync<Exam>(userId, id, ct);
        if (exam.Status != ExamStatus.Submitted) throw AppException.Conflict("Submit the exam first.");
        var attempts = await uow.Owned<QuestionAttempt>(userId).Where(a => a.ExamId == id).ToListAsync(ct);
        var rows = await RowsAsync(userId, id, ct);
        var items = rows.Select(x =>
        {
            var attempt = attempts.FirstOrDefault(a => a.QuestionId == x.Question.Id);
            return new ExamResultItem(x.Item.Order, x.Dto, x.Item.Answer, attempt?.IsCorrect,
                x.Question.CorrectAnswer, x.Question.Explanation, Json.Options(x.Question.OptionsJson), attempt?.Id);
        }).ToList();
        var weak = items.Where(i => i.IsCorrect == false && i.Question.Topic.Length > 0)
            .GroupBy(i => i.Question.Topic).OrderByDescending(g => g.Count()).Select(g => g.Key).Take(5).ToList();
        return new ExamResult(Summary(exam), items.Count(i => i.IsCorrect == true),
            items.Count(i => i.IsCorrect == false), items.Count(i => i.IsCorrect is null), weak, items);
    }

    private async Task<List<(ExamQuestion Item, Question Question, QuestionDto Dto)>> RowsAsync(
        Guid userId, Guid examId, CancellationToken ct)
    {
        var items = await uow.Owned<ExamQuestion>(userId).Where(q => q.ExamId == examId)
            .OrderBy(q => q.Order).ToListAsync(ct);
        var ids = items.Select(i => i.QuestionId).ToList();
        var questions = await uow.Owned<Question>(userId).Where(q => ids.Contains(q.Id)).ToDictionaryAsync(q => q.Id, ct);
        var slideIds = questions.Values.Select(q => q.SlideId).ToList();
        var numbers = await uow.Owned<Slide>(userId).Where(s => slideIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Number, ct);
        return items.Select(i =>
        {
            var q = questions[i.QuestionId];
            return (i, q, QuestionDto.From(q, numbers[q.SlideId]));
        }).ToList();
    }

    private static ExamSummary Summary(Exam e) =>
        new(e.Id, e.Title, e.Status, e.DurationMinutes, e.StartedAt, e.SubmittedAt, e.CreatedAt);
}
