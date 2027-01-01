using FinalQ.Domain.Common;
using FinalQ.Domain.Enums;

namespace FinalQ.Domain.Entities;

public class Subscription : OwnedEntity
{
    public SubscriptionStatus Status { get; set; }
    public required string PaymentReference { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
}
