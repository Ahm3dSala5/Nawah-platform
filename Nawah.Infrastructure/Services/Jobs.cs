using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Application.Generation;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Infrastructure.Services;

// In-process queue. Jobs are persisted and re-queued on startup, so run a single instance.
public class JobQueue : IJobQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();

    public ValueTask EnqueueAsync(Guid jobId, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(jobId, ct);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

public class JobWorker(IJobQueue queue, IServiceScopeFactory scopes, ILogger<JobWorker> logger) : BackgroundService
{
    private const int Parallelism = 3;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await RecoverAsync(ct);
        await Task.WhenAll(Enumerable.Range(0, Parallelism).Select(_ => ConsumeAsync(ct)));
    }

    private async Task RecoverAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var pending = await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().Repository<AiJob>().Query()
                .Where(j => j.Status == JobStatus.Pending || j.Status == JobStatus.Running)
                .OrderBy(j => j.CreatedAt).Select(j => j.Id).ToListAsync(ct);
            foreach (var id in pending) await queue.EnqueueAsync(id, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Could not recover pending jobs.");
        }
    }

    private async Task ConsumeAsync(CancellationToken ct)
    {
        await foreach (var id in queue.ReadAllAsync(ct))
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<JobRunner>().RunAsync(id, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                logger.LogError(e, "Job {JobId} failed.", id);
                var message = e is AppException or InvalidDataException ? e.Message : "Processing failed.";
                try
                {
                    // A fresh scope, because the failed one may hold unsaveable changes.
                    using var scope = scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<JobRunner>().FailAsync(id, message, ct);
                }
                catch (Exception inner)
                {
                    logger.LogError(inner, "Could not mark job {JobId} as failed.", id);
                }
            }
        }
    }
}
