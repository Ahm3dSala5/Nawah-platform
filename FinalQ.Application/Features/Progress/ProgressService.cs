using Microsoft.EntityFrameworkCore;

namespace FinalQ.Application.Progress;

public class ProgressService(IUnitOfWork uow)
{
    public async Task<List<WeakConcept>> WeakConceptsAsync(Guid userId, CancellationToken ct)
    {
        var missed = await uow.Owned<QuestionAttempt>(userId).Where(a => a.IsCorrect == false)
            .Join(uow.Owned<Question>(userId), a => a.QuestionId, q => q.Id,
                (a, q) => new { q.Topic, q.LectureId, q.SlideId, q.Explanation })
            .Where(x => x.Topic != "").ToListAsync(ct);
        var top = missed.GroupBy(x => (x.LectureId, x.Topic)).OrderByDescending(g => g.Count()).Take(10).ToList();
        var lectureIds = top.Select(g => g.Key.LectureId).ToList();
        var slideIds = top.Select(g => g.First().SlideId).ToList();
        var titles = await uow.Owned<Lecture>(userId).Where(l => lectureIds.Contains(l.Id))
            .ToDictionaryAsync(l => l.Id, l => l.Title, ct);
        var numbers = await uow.Owned<Slide>(userId).Where(s => slideIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Number, ct);
        return top.Select(g => new WeakConcept(g.Key.Topic, g.Count(), g.Key.LectureId, titles[g.Key.LectureId],
            numbers[g.First().SlideId], g.First().Explanation)).ToList();
    }

    public async Task<Analytics> AnalyticsAsync(Guid userId, CancellationToken ct)
    {
        var attempts = uow.Owned<QuestionAttempt>(userId);
        var graded = await attempts.CountAsync(a => a.IsCorrect != null, ct);
        var correct = await attempts.CountAsync(a => a.IsCorrect == true, ct);
        var since = DateTime.UtcNow.Date.AddDays(-6);
        var recent = await attempts.Where(a => a.CreatedAt >= since).Select(a => a.CreatedAt).ToListAsync(ct);
        var week = Enumerable.Range(0, 7).Select(i => since.AddDays(i))
            .Select(d => new DayActivity(DateOnly.FromDateTime(d), recent.Count(x => x.Date == d))).ToList();
        var minutes = await uow.Owned<StudySession>(userId).Where(s => s.StartedAt >= since)
            .SumAsync(s => s.Minutes, ct);
        var topics = await attempts.Where(a => a.IsCorrect != null)
            .Join(uow.Owned<Question>(userId), a => a.QuestionId, q => q.Id, (a, q) => new { q.Topic, a.IsCorrect })
            .Where(x => x.Topic != "").GroupBy(x => x.Topic)
            .Select(g => new { Topic = g.Key, Total = g.Count(), Right = g.Count(x => x.IsCorrect == true) })
            .ToListAsync(ct);
        return new Analytics(await attempts.CountAsync(ct), graded == 0 ? null : correct * 100 / graded,
            await uow.Owned<Slide>(userId).CountAsync(ct), Math.Round(minutes / 60.0, 1), week,
            topics.OrderByDescending(t => t.Total).Take(10)
                .Select(t => new TopicAccuracy(t.Topic, t.Total, t.Right * 100 / t.Total)).ToList());
    }
}
