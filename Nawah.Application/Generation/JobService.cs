using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Generation;

public record JobDto(Guid Id, JobType Type, Guid TargetId, JobStatus Status, int Total, int Done, string? Error)
{
    public static JobDto From(AiJob j) => new(j.Id, j.Type, j.TargetId, j.Status, j.Total, j.Done, j.Error);
}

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
