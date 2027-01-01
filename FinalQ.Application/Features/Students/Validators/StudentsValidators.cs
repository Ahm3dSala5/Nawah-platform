using FluentValidation;

namespace FinalQ.Application.Students;

public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.AcademicYear).InclusiveBetween(1, 10);
        RuleFor(x => x.Semester).InclusiveBetween(1, 4);
        RuleFor(x => x.Program).MaximumLength(100);
        RuleFor(x => x.UiLanguage).Must(v => v is null or "ar" or "en");
        RuleFor(x => x.ExplanationLanguage).Must(v => v is null or "ar" or "en" or "mixed");
        RuleFor(x => x.QuestionLanguage).Must(v => v is null or "ar" or "en");
        RuleFor(x => x.Difficulty).IsInEnum();
        RuleFor(x => x.Theme).IsInEnum();
        RuleFor(x => x.SessionMinutes).InclusiveBetween(5, 180);
    }
}
