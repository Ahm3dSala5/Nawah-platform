using Nawah.Domain.Enums;
using Nawah.Domain.Common;

namespace Nawah.Domain.Entities;

public class AiJob : OwnedEntity
{
    public JobType Type { get; set; }
    public Guid TargetId { get; set; }
    public string Payload { get; set; } = "{}";
    public JobStatus Status { get; set; }
    public int Total { get; set; }
    public int Done { get; set; }
    public string? Error { get; set; }
}
