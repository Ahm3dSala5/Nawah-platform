using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Study;

public record NoteRequest(
    [Required, StringLength(200)] string Title,
    [StringLength(20000)] string? Body,
    Guid? LectureId, Guid? SlideId, Guid? QuestionId);

public record SessionRequest(Guid? LectureId);

public record PlanTaskRequest(
    [Required, StringLength(200)] string Title,
    PlanTaskKind Kind,
    DateOnly DueDate,
    Guid? LectureId,
    bool Done = false);

public record GeneratePlanRequest(
    [Required, MinLength(1), MaxLength(100)] List<Guid> LectureIds,
    DateOnly StartDate,
    DateOnly ExamDate,
    [Range(1, 200)] int SlidesPerDay = 40,
    List<DayOfWeek>? RestDays = null);

public record TopicStat(string Topic, int Attempts, int Accuracy);
public record Dashboard(int Lectures, int QuestionsSolved, int? Accuracy, int StudyMinutes, int DueFlashcards,
    int StreakDays, List<TopicStat> WeakTopics, List<PlanTask> Today, Guid? ContinueLectureId);

public class StudyService(IUnitOfWork uow)
{
    public async Task<List<Note>> NotesAsync(Guid userId, Guid? lectureId, string? search, CancellationToken ct)
    {
        var query = uow.Owned<Note>(userId);
        if (lectureId is not null) query = query.Where(n => n.LectureId == lectureId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(n => n.Title.Contains(search) || n.Body.Contains(search));
        return await query.OrderByDescending(n => n.CreatedAt).Take(200).ToListAsync(ct);
    }

    public async Task<Guid> CreateNoteAsync(Guid userId, NoteRequest r, CancellationToken ct)
    {
        await CheckLinksAsync(userId, r, ct);
        return await uow.CreateAsync(new Note
        {
            OwnerId = userId, Title = r.Title, Body = r.Body ?? "",
            LectureId = r.LectureId, SlideId = r.SlideId, QuestionId = r.QuestionId
        }, ct);
    }

    public async Task UpdateNoteAsync(Guid userId, Guid id, NoteRequest r, CancellationToken ct)
    {
        var note = await uow.GetOwnedAsync<Note>(userId, id, ct);
        await CheckLinksAsync(userId, r, ct);
        (note.Title, note.Body, note.LectureId, note.SlideId, note.QuestionId) =
            (r.Title, r.Body ?? "", r.LectureId, r.SlideId, r.QuestionId);
        await uow.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync<T>(Guid userId, Guid id, CancellationToken ct) where T : OwnedEntity
    {
        uow.Repository<T>().Remove(await uow.GetOwnedAsync<T>(userId, id, ct));
        await uow.SaveChangesAsync(ct);
    }

    public async Task<Guid> StartSessionAsync(Guid userId, SessionRequest r, CancellationToken ct)
    {
        if (r.LectureId is { } lecture) await uow.GetOwnedAsync<Lecture>(userId, lecture, ct);
        return await uow.CreateAsync(new StudySession { OwnerId = userId, LectureId = r.LectureId }, ct);
    }

    public async Task<StudySession> StopSessionAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var session = await uow.GetOwnedAsync<StudySession>(userId, id, ct);
        if (session.EndedAt is null)
        {
            session.EndedAt = DateTime.UtcNow;
            // Cap forgotten timers so they do not distort the statistics.
            session.Minutes = Math.Clamp((int)(session.EndedAt.Value - session.StartedAt).TotalMinutes, 0, 240);
            await uow.SaveChangesAsync(ct);
        }
        return session;
    }

    public async Task<List<PlanTask>> PlanAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct) =>
        await uow.Owned<PlanTask>(userId).Where(t => t.DueDate >= from && t.DueDate <= to)
            .OrderBy(t => t.DueDate).ToListAsync(ct);

    public async Task<Guid> CreateTaskAsync(Guid userId, PlanTaskRequest r, CancellationToken ct)
    {
        if (r.LectureId is { } lecture) await uow.GetOwnedAsync<Lecture>(userId, lecture, ct);
        return await uow.CreateAsync(new PlanTask
        {
            OwnerId = userId, Title = r.Title, Kind = r.Kind, DueDate = r.DueDate, LectureId = r.LectureId,
            DoneAt = r.Done ? DateTime.UtcNow : null
        }, ct);
    }

    public async Task UpdateTaskAsync(Guid userId, Guid id, PlanTaskRequest r, CancellationToken ct)
    {
        var task = await uow.GetOwnedAsync<PlanTask>(userId, id, ct);
        if (r.LectureId is { } lecture) await uow.GetOwnedAsync<Lecture>(userId, lecture, ct);
        (task.Title, task.Kind, task.DueDate, task.LectureId) = (r.Title, r.Kind, r.DueDate, r.LectureId);
        task.DoneAt = r.Done ? task.DoneAt ?? DateTime.UtcNow : null;
        await uow.SaveChangesAsync(ct);
    }

    // Spreads lectures over the days before the exam without exceeding the daily load.
    public async Task<List<PlanTask>> GeneratePlanAsync(Guid userId, GeneratePlanRequest r, CancellationToken ct)
    {
        if (r.ExamDate <= r.StartDate || r.ExamDate.DayNumber - r.StartDate.DayNumber > 365)
            throw AppException.Invalid("Exam date must be within a year after the start date.");
        var days = Enumerable.Range(0, r.ExamDate.DayNumber - r.StartDate.DayNumber)
            .Select(i => r.StartDate.AddDays(i))
            .Where(d => r.RestDays?.Contains(d.DayOfWeek) != true).ToList();
        var lectures = await uow.Owned<Lecture>(userId).Where(l => r.LectureIds.Contains(l.Id)).ToListAsync(ct);
        if (lectures.Count == 0) throw AppException.Invalid("Choose at least one of your lectures.");

        var tasks = new List<PlanTask>();
        var day = 0;
        var load = 0;
        foreach (var lecture in lectures.OrderBy(l => r.LectureIds.IndexOf(l.Id)))
        {
            var first = 1;
            var total = Math.Max(1, lecture.SlideCount);
            while (first <= total)
            {
                if (load >= r.SlidesPerDay) (day, load) = (day + 1, 0);
                if (day >= days.Count)
                    throw AppException.Invalid("Not enough days. Raise the daily load or remove lectures.");
                var last = Math.Min(total, first + r.SlidesPerDay - load - 1);
                var title = $"{lecture.Title} ({first}-{last})";
                tasks.Add(new PlanTask
                {
                    OwnerId = userId, LectureId = lecture.Id, Kind = PlanTaskKind.Study, DueDate = days[day],
                    Title = title.Length > 200 ? title[^200..] : title
                });
                load += last - first + 1;
                first = last + 1;
            }
        }
        foreach (var task in tasks) await uow.Repository<PlanTask>().AddAsync(task, ct);
        await uow.SaveChangesAsync(ct);
        return tasks;
    }

    // Today is passed by the client because it depends on the student's time zone.
    public async Task<Dashboard> DashboardAsync(Guid userId, DateOnly today, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var attempts = uow.Owned<QuestionAttempt>(userId);
        var graded = await attempts.CountAsync(a => a.IsCorrect != null, ct);
        var correct = await attempts.CountAsync(a => a.IsCorrect == true, ct);

        var topics = await attempts.Where(a => a.IsCorrect != null)
            .Join(uow.Owned<Question>(userId), a => a.QuestionId, q => q.Id, (a, q) => new { q.Topic, a.IsCorrect })
            .Where(x => x.Topic != "")
            .GroupBy(x => x.Topic)
            .Select(g => new { Topic = g.Key, Total = g.Count(), Right = g.Count(x => x.IsCorrect == true) })
            .ToListAsync(ct);
        var weak = topics.Where(t => t.Total >= 3)
            .Select(t => new TopicStat(t.Topic, t.Total, t.Right * 100 / t.Total))
            .Where(t => t.Accuracy < 60).OrderBy(t => t.Accuracy).Take(5).ToList();

        var since = now.AddDays(-365);
        var active = (await attempts.Where(a => a.CreatedAt >= since).Select(a => a.CreatedAt).ToListAsync(ct))
            .Select(d => d.Date).ToHashSet();
        var day = active.Contains(now.Date) ? now.Date : now.Date.AddDays(-1);
        var streak = 0;
        while (active.Contains(day)) (streak, day) = (streak + 1, day.AddDays(-1));

        var last = await uow.Owned<StudySession>(userId).Where(s => s.LectureId != null)
            .OrderByDescending(s => s.StartedAt).FirstOrDefaultAsync(ct);

        return new Dashboard(
            await uow.Owned<Lecture>(userId).CountAsync(ct),
            await attempts.CountAsync(ct),
            graded == 0 ? null : correct * 100 / graded,
            await uow.Owned<StudySession>(userId).SumAsync(s => s.Minutes, ct),
            await uow.Owned<Flashcard>(userId).CountAsync(f => f.DueAt <= now, ct),
            streak, weak, await PlanAsync(userId, today, today, ct), last?.LectureId);
    }

    private async Task CheckLinksAsync(Guid userId, NoteRequest r, CancellationToken ct)
    {
        if (r.LectureId is { } l) await uow.GetOwnedAsync<Lecture>(userId, l, ct);
        if (r.SlideId is { } s) await uow.GetOwnedAsync<Slide>(userId, s, ct);
        if (r.QuestionId is { } q) await uow.GetOwnedAsync<Question>(userId, q, ct);
    }
}
