using FluentValidation;

namespace FinalQ.Application.Generation;

public class GenerateQuestionsRequestValidator : AbstractValidator<GenerateQuestionsRequest>
{
    public GenerateQuestionsRequestValidator()
    {
        RuleFor(x => x.PerSlide).InclusiveBetween(1, 10);
        RuleFor(x => x.Language).Must(v => v is null or "ar" or "en");
        RuleFor(x => x.Difficulty).IsInEnum();
        RuleForEach(x => x.Types).IsInEnum();
        RuleFor(x => x.FromSlide).InclusiveBetween(1, 1000);
        RuleFor(x => x.ToSlide).InclusiveBetween(1, 1000);
    }
}
