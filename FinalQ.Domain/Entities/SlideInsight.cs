using FinalQ.Domain.Common;

namespace FinalQ.Domain.Entities;

public class SlideInsight : OwnedEntity
{
    public Guid SlideId { get; set; }
    public required string Language { get; set; }
    public string Simple { get; set; } = "";
    public string Detailed { get; set; } = "";
    public string Example { get; set; } = "";
    public string HighlightsJson { get; set; } = "[]";
}
