using FluentValidation;

namespace FinalQ.Application.Lectures;

public class FolderRequestValidator : AbstractValidator<FolderRequest>
{
    public FolderRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
    }
}

public class UpdateLectureRequestValidator : AbstractValidator<UpdateLectureRequest>
{
    public UpdateLectureRequestValidator()
    {
        RuleFor(x => x.Title).Length(1, 200);
        RuleFor(x => x.Tags).MaximumLength(500);
    }
}

public class HighlightRequestValidator : AbstractValidator<HighlightRequest>
{
    public HighlightRequestValidator()
    {
        RuleFor(x => x.Text).NotNull().MaximumLength(2000);
    }
}
