using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using FinalQ.Application.Abstractions;
using FinalQ.Application.Common;
using FinalQ.Domain.Entities;
using FinalQ.Domain.Enums;

namespace FinalQ.Application.Generation;

public class JobService(IUnitOfWork uow, IJobQueue queue)
{
    private const int MaxActiveJobs = 5;

    public async Task<Guid> StartAsync(Guid userId, JobType type, Guid targetId, object payload, CancellationToken ct)
    {
        await EnsureCapacityAsync(userId, ct);
        var id = await uow.CreateAsync(new AiJob
        {
            OwnerId = userId, Type = type, TargetId = targetId,
            Payload = JsonSerializer.Serialize(payload, Json.Web)
        }, ct);
        await queue.EnqueueAsync(id, ct);
        return id;
    }

    // Extraction is not capped so that uploading a whole year of lectures works.
    public async Task EnsureCapacityAsync(Guid userId, CancellationToken ct)
    {
        var active = await uow.Owned<AiJob>(userId).CountAsync(
            j => j.Type != JobType.Extract && (j.Status == JobStatus.Pending || j.Status == JobStatus.Running), ct);
        if (active >= MaxActiveJobs)
            throw new AppException(429, "too_many_jobs", "Wait for your current generations to finish.");
    }

    public async Task<JobDto> GetAsync(Guid userId, Guid id, CancellationToken ct) =>
        JobDto.From(await uow.GetOwnedAsync<AiJob>(userId, id, ct));
}
