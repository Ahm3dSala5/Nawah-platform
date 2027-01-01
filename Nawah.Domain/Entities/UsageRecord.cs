using Nawah.Domain.Common;
using Nawah.Domain.Enums;

namespace Nawah.Domain.Entities;

public class UsageRecord : OwnedEntity
{
    public UsageMetric Metric { get; set; }
    public required string Period { get; set; }
    public int Count { get; set; }
}
