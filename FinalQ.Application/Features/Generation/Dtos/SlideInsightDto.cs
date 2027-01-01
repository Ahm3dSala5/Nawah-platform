namespace FinalQ.Application.Generation;

public record SlideInsightDto(Guid SlideId, string Language, string Simple, string Detailed, string Example,
    List<HighlightItem> Highlights);
