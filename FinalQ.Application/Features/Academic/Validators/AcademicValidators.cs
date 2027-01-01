using FluentValidation;

namespace FinalQ.Application.Academic;

public class UniversityRequestValidator : AbstractValidator<UniversityRequest>
{
    public UniversityRequestValidator()
    {
        RuleFor(x => x.CountryId).NotEmpty();
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NameEn).NotEmpty().MaximumLength(200);
    }
}

public class FacultyRequestValidator : AbstractValidator<FacultyRequest>
{
    public FacultyRequestValidator()
    {
        RuleFor(x => x.UniversityId).NotEmpty();
        RuleFor(x => x.Discipline).IsInEnum();
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NameEn).NotEmpty().MaximumLength(200);
    }
}

public class DepartmentRequestValidator : AbstractValidator<DepartmentRequest>
{
    public DepartmentRequestValidator()
    {
        RuleFor(x => x.FacultyId).NotEmpty();
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(200);
        RuleFor(x => x.NameEn).NotEmpty().MaximumLength(200);
    }
}
