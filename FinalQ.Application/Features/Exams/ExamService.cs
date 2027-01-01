using Microsoft.EntityFrameworkCore;
using FinalQ.Application.Abstractions;
using FinalQ.Application.Common;
using FinalQ.Application.Generation;
using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Exams;

public class ExamService(IUnitOfWork uow, JobService jobs, GradingService grading)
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
        {
            var grade = string.IsNullOrWhiteSpace(item.Answer)
                ? new WrittenGrade(false, null)
                : await grading.GradeAsync(question, item.Answer, ct);
            await uow.Repository<QuestionAttempt>().AddAsync(new QuestionAttempt
            {
                OwnerId = userId, ExamId = id, QuestionId = question.Id, Answer = item.Answer ?? "",
                IsCorrect = grade.IsCorrect, Feedback = grade.Feedback
            }, ct);
        }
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
                x.Question.CorrectAnswer, x.Question.Explanation, Json.Options(x.Question.OptionsJson), attempt?.Id,
                attempt?.Feedback);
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
