using FinalQ.Domain.Common;
using FinalQ.Domain.Enums;

namespace FinalQ.Domain.Entities;

public class UsageRecord : OwnedEntity
{
    public UsageMetric Metric { get; set; }
    public required string Period { get; set; }
    public int Count { get; set; }
}
