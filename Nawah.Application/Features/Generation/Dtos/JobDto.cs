using Nawah.Domain.Entities;
using Nawah.Domain.Enums;
using System.Text.Json;

namespace Nawah.Application.Generation;

public record JobDto(Guid Id, JobType Type, Guid TargetId, JobStatus Status, int Total, int Done, string? Error)
{
    public static JobDto From(AiJob j) => new(j.Id, j.Type, j.TargetId, j.Status, j.Total, j.Done, j.Error);
}
