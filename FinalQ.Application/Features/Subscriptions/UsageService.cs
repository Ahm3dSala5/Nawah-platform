using Microsoft.EntityFrameworkCore;

namespace FinalQ.Application.Subscriptions;

public class UsageService(IUnitOfWork uow, SubscriptionOptions options)
{
    public async Task<bool> IsProAsync(Guid userId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return await uow.Owned<Subscription>(userId)
            .AnyAsync(s => s.Status == SubscriptionStatus.Active && s.EndsAt > now, ct);
    }

    public async Task<PlanLimits> LimitsAsync(Guid userId, CancellationToken ct) =>
        await IsProAsync(userId, ct) ? options.Pro : options.Free;

    public async Task<int> UsedAsync(Guid userId, UsageMetric metric, CancellationToken ct)
    {
        var period = Period(metric);
        return await uow.Owned<UsageRecord>(userId).Where(u => u.Metric == metric && u.Period == period)
            .SumAsync(u => u.Count, ct);
    }

    public async Task<int> RemainingAsync(Guid userId, UsageMetric metric, CancellationToken ct)
    {
        var limits = await LimitsAsync(userId, ct);
        var limit = metric switch
        {
            UsageMetric.Lectures => limits.LecturesPerMonth,
            UsageMetric.Questions => limits.QuestionsPerMonth,
            _ => limits.MessagesPerDay
        };
        return Math.Max(0, limit - await UsedAsync(userId, metric, ct));
    }

    public async Task EnsureAsync(Guid userId, UsageMetric metric, CancellationToken ct)
    {
        if (await RemainingAsync(userId, metric, ct) == 0)
            throw new AppException(402, "quota", $"You reached your plan limit for {metric}.");
    }

    // Counted separately from the data so that deleting items does not give quota back.
    public async Task RecordAsync(Guid userId, UsageMetric metric, int amount, CancellationToken ct)
    {
        if (amount <= 0) return;
        var period = Period(metric);
        var record = await uow.Owned<UsageRecord>(userId)
            .FirstOrDefaultAsync(u => u.Metric == metric && u.Period == period, ct);
        if (record is null)
            await uow.Repository<UsageRecord>().AddAsync(
                new UsageRecord { OwnerId = userId, Metric = metric, Period = period, Count = amount }, ct);
        else record.Count += amount;
        await uow.SaveChangesAsync(ct);
    }

    // Messages reset daily, everything else monthly (UTC).
    private static string Period(UsageMetric metric) =>
        DateTime.UtcNow.ToString(metric == UsageMetric.Messages ? "yyyy-MM-dd" : "yyyy-MM",
            System.Globalization.CultureInfo.InvariantCulture);
}
