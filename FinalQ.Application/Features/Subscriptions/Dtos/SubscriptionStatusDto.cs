using FinalQ.Application.Common;

namespace FinalQ.Application.Subscriptions;

public record SubscriptionStatusDto(bool IsPro, DateTime? EndsAt, bool PendingReview, decimal PriceEgp,
    string PaymentInstructions, PlanLimits Limits, int LecturesUsed, int QuestionsUsed, int MessagesUsed, long StorageUsed);
