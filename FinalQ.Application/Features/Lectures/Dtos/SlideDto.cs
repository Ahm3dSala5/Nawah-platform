namespace FinalQ.Application.Lectures;

public record SlideDto(Guid Id, int Number, string Text, string StudentHighlight, List<QuestionDto> Questions);
