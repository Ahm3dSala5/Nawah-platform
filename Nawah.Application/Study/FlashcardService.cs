using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Domain.Entities;

namespace Nawah.Application.Study;

public record FlashcardRequest(
    [Required, StringLength(1000)] string Front,
    [Required, StringLength(4000)] string Back,
    Guid? LectureId,
    bool IsHard = false);

public record ReviewRequest([Range(0, 3)] int Grade);

public class FlashcardService(IUnitOfWork uow)
{
    public async Task<List<Flashcard>> ListAsync(Guid userId, Guid? lectureId, bool dueOnly, CancellationToken ct)
    {
        var query = uow.Owned<Flashcard>(userId);
        if (lectureId is not null) query = query.Where(f => f.LectureId == lectureId);
        var now = DateTime.UtcNow;
        if (dueOnly) query = query.Where(f => f.DueAt <= now);
        return await query.OrderBy(f => f.DueAt).Take(200).ToListAsync(ct);
    }

    public async Task<Guid> CreateAsync(Guid userId, FlashcardRequest r, CancellationToken ct)
    {
        if (r.LectureId is { } lecture) await uow.GetOwnedAsync<Lecture>(userId, lecture, ct);
        return await uow.CreateAsync(new Flashcard
        {
            OwnerId = userId, LectureId = r.LectureId, Front = r.Front, Back = r.Back, IsHard = r.IsHard
        }, ct);
    }

    public async Task UpdateAsync(Guid userId, Guid id, FlashcardRequest r, CancellationToken ct)
    {
        var card = await uow.GetOwnedAsync<Flashcard>(userId, id, ct);
        (card.Front, card.Back, card.IsHard) = (r.Front, r.Back, r.IsHard);
        await uow.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken ct)
    {
        uow.Repository<Flashcard>().Remove(await uow.GetOwnedAsync<Flashcard>(userId, id, ct));
        await uow.SaveChangesAsync(ct);
    }

    // Simplified SM-2. Grade: 0 again, 1 hard, 2 good, 3 easy.
    public async Task<Flashcard> ReviewAsync(Guid userId, Guid id, ReviewRequest r, CancellationToken ct)
    {
        var card = await uow.GetOwnedAsync<Flashcard>(userId, id, ct);
        if (r.Grade == 0)
        {
            card.Repetitions = 0;
            card.IntervalDays = 0;
            card.Ease = Math.Max(1.3, card.Ease - 0.2);
            card.DueAt = DateTime.UtcNow.AddMinutes(10);
        }
        else
        {
            card.Ease = Math.Clamp(card.Ease + (r.Grade - 2) * 0.15, 1.3, 3.0);
            var factor = r.Grade == 1 ? 1.2 : card.Ease;
            card.IntervalDays = card.Repetitions == 0
                ? 1
                : Math.Min(365, (int)Math.Ceiling(card.IntervalDays * factor));
            card.Repetitions++;
            card.DueAt = DateTime.UtcNow.AddDays(card.IntervalDays);
        }
        card.IsHard = r.Grade <= 1;
        await uow.SaveChangesAsync(ct);
        return card;
    }
}
