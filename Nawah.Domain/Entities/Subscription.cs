using Nawah.Domain.Common;
using Nawah.Domain.Enums;

namespace Nawah.Domain.Entities;

public class Subscription : OwnedEntity
{
    public SubscriptionStatus Status { get; set; }
    public required string PaymentReference { get; set; }
    public DateTime? StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
}
