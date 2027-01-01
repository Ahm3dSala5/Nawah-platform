using Microsoft.EntityFrameworkCore;

namespace FinalQ.Application.Subscriptions;

// Payments are confirmed manually by an admin until a payment gateway is chosen.
public class SubscriptionService(IUnitOfWork uow, UsageService usage, SubscriptionOptions options)
{
    public async Task<SubscriptionStatusDto> GetAsync(Guid userId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var mine = await uow.Owned<Subscription>(userId).ToListAsync(ct);
        var endsAt = mine.Where(s => s.Status == SubscriptionStatus.Active && s.EndsAt > now).Max(s => s.EndsAt);
        return new SubscriptionStatusDto(endsAt is not null, endsAt,
            mine.Any(s => s.Status == SubscriptionStatus.Pending), options.PriceEgp, options.PaymentInstructions,
            await usage.LimitsAsync(userId, ct),
            await usage.UsedAsync(userId, UsageMetric.Lectures, ct),
            await usage.UsedAsync(userId, UsageMetric.Questions, ct),
            await usage.UsedAsync(userId, UsageMetric.Messages, ct),
            await uow.Owned<Lecture>(userId).SumAsync(l => l.SizeBytes, ct));
    }

    public async Task RequestAsync(Guid userId, SubscribeRequest r, CancellationToken ct)
    {
        if (await uow.Owned<Subscription>(userId).AnyAsync(s => s.Status == SubscriptionStatus.Pending, ct))
            throw AppException.Conflict("A payment is already waiting for review.");
        await uow.CreateAsync(new Subscription { OwnerId = userId, PaymentReference = r.PaymentReference.Trim() }, ct);
    }

    public async Task<List<PendingSubscriptionDto>> PendingAsync(CancellationToken ct) =>
        await uow.Repository<Subscription>().Query().Where(s => s.Status == SubscriptionStatus.Pending)
            .Join(uow.Repository<User>().Query(), s => s.OwnerId, u => u.Id,
                (s, u) => new PendingSubscriptionDto(s.Id, u.Email, s.PaymentReference, s.CreatedAt))
            .ToListAsync(ct);

    public async Task ReviewAsync(Guid id, bool approve, CancellationToken ct)
    {
        var subscription = await uow.Repository<Subscription>().GetByIdAsync(id, ct)
            ?? throw AppException.NotFound("Subscription");
        if (subscription.Status != SubscriptionStatus.Pending) throw AppException.Conflict("Already reviewed.");
        subscription.Status = approve ? SubscriptionStatus.Active : SubscriptionStatus.Rejected;
        if (approve)
        {
            var now = DateTime.UtcNow;
            // An early renewal extends the running month.
            var current = await uow.Owned<Subscription>(subscription.OwnerId)
                .Where(s => s.Status == SubscriptionStatus.Active && s.EndsAt > now)
                .Select(s => s.EndsAt).ToListAsync(ct);
            subscription.StartsAt = current.Max() ?? now;
            subscription.EndsAt = subscription.StartsAt.Value.AddMonths(1);
        }
        await uow.SaveChangesAsync(ct);
    }
}
