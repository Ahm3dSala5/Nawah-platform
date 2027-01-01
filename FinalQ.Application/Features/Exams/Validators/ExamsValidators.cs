using FluentValidation;

namespace FinalQ.Application.Exams;

public class AnswerRequestValidator : AbstractValidator<AnswerRequest>
{
    public AnswerRequestValidator()
    {
        RuleFor(x => x.Answer).NotEmpty().MaximumLength(5000);
    }
}

public class SelfGradeRequestValidator : AbstractValidator<SelfGradeRequest>
{
    public SelfGradeRequestValidator()
    {
    }
}

public class ReportRequestValidator : AbstractValidator<ReportRequest>
{
    public ReportRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public class CreateExamRequestValidator : AbstractValidator<CreateExamRequest>
{
    public CreateExamRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Count).InclusiveBetween(1, 100);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(1, 300);
        RuleFor(x => x.Language).Must(v => v is null or "ar" or "en");
        RuleFor(x => x.Difficulty).IsInEnum();
        RuleForEach(x => x.Types).IsInEnum();
    }
}

public class ExamAnswerRequestValidator : AbstractValidator<ExamAnswerRequest>
{
    public ExamAnswerRequestValidator()
    {
        RuleFor(x => x.Answer).MaximumLength(5000);
    }
}
