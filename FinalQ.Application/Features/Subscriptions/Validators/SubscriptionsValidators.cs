using FluentValidation;

namespace FinalQ.Application.Subscriptions;

public class SubscribeRequestValidator : AbstractValidator<SubscribeRequest>
{
    public SubscribeRequestValidator()
    {
        RuleFor(x => x.PaymentReference).NotEmpty().Length(4, 100);
    }
}
