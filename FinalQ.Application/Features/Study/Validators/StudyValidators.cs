using FluentValidation;

namespace FinalQ.Application.Study;

public class FlashcardRequestValidator : AbstractValidator<FlashcardRequest>
{
    public FlashcardRequestValidator()
    {
        RuleFor(x => x.Front).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Back).NotEmpty().MaximumLength(4000);
    }
}

public class ReviewRequestValidator : AbstractValidator<ReviewRequest>
{
    public ReviewRequestValidator()
    {
        RuleFor(x => x.Grade).InclusiveBetween(0, 3);
    }
}

public class ChatRequestValidator : AbstractValidator<ChatRequest>
{
    public ChatRequestValidator()
    {
        RuleFor(x => x.Message).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.SlideNumber).InclusiveBetween(1, 1000);
        RuleFor(x => x.Level).Must(v => v is "Beginner" or "Simple" or "Intermediate" or "Advanced" or "Expert");
    }
}

public class NoteRequestValidator : AbstractValidator<NoteRequest>
{
    public NoteRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Body).MaximumLength(20000);
    }
}

public class PlanTaskRequestValidator : AbstractValidator<PlanTaskRequest>
{
    public PlanTaskRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Kind).IsInEnum();
    }
}

public class GeneratePlanRequestValidator : AbstractValidator<GeneratePlanRequest>
{
    public GeneratePlanRequestValidator()
    {
        RuleFor(x => x.LectureIds).NotEmpty().Must(v => v is null || v.Count <= 100);
        RuleFor(x => x.SlidesPerDay).InclusiveBetween(1, 200);
        RuleFor(x => x.ExamDate).GreaterThan(x => x.StartDate);
    }
}
