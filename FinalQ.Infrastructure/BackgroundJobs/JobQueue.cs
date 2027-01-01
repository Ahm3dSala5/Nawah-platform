using System.Threading.Channels;
using FinalQ.Application.Abstractions;

namespace FinalQ.Infrastructure.BackgroundJobs;

// In-process queue. Jobs are persisted and re-queued on startup, so run a single instance.
public class JobQueue : IJobQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();

    public ValueTask EnqueueAsync(Guid jobId, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(jobId, ct);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}
