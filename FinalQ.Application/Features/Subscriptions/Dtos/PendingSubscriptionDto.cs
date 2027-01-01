namespace FinalQ.Application.Subscriptions;

public record PendingSubscriptionDto(Guid Id, string Email, string PaymentReference, DateTime CreatedAt);
