using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace FinalQ.Application.Generation;

// Explanation and highlights of one slide, generated once per language and then cached.
public class InsightService(IUnitOfWork uow, IAiClient ai, IFileStorage storage)
{
    public async Task<SlideInsightDto> GetAsync(Guid userId, Guid slideId, string language, CancellationToken ct)
    {
        language = language == "en" ? "en" : "ar";
        var slide = await uow.GetOwnedAsync<Slide>(userId, slideId, ct);
        var cached = await uow.Owned<SlideInsight>(userId)
            .FirstOrDefaultAsync(i => i.SlideId == slideId && i.Language == language, ct);
        if (cached is not null) return ToDto(cached);

        var lecture = await uow.GetOwnedAsync<Lecture>(userId, slide.LectureId, ct);
        AiImage? image = null;
        if (lecture.ContentType.StartsWith("image/"))
        {
            await using var file = storage.OpenRead(lecture.StorageKey);
            using var memory = new MemoryStream();
            await file.CopyToAsync(memory, ct);
            image = new AiImage(lecture.ContentType, memory.ToArray());
        }
        else if (slide.Text.Length == 0) throw AppException.Invalid("This slide has no text to explain.");

        var reply = await ai.CompleteAsync(
            $"You explain one lecture slide to a university student. {QuestionGenerator.Guard} " +
            "Reply with only a JSON object {\"simple\", \"detailed\", \"example\", " +
            "\"highlights\": [{\"type\": \"Definition|Concept|Formula|Exam\", \"text\", \"why\"}]}.",
            [new AiTurn("user", $"Language: {language}.\n<slide>\n{slide.Text}\n</slide>")], image, 4096, ct);

        using var json = Json.ParseObject(reply);
        var highlights = new List<HighlightItem>();
        if (json.RootElement.TryGetProperty("highlights", out var list) && list.ValueKind == JsonValueKind.Array)
            highlights = list.EnumerateArray()
                .Select(h => new HighlightItem(h.Text("type"), h.Text("text"), h.Text("why")))
                .Where(h => h.Text.Length > 0).ToList();

        var insight = new SlideInsight
        {
            OwnerId = userId, SlideId = slideId, Language = language,
            Simple = json.RootElement.Text("simple"), Detailed = json.RootElement.Text("detailed"),
            Example = json.RootElement.Text("example"),
            HighlightsJson = JsonSerializer.Serialize(highlights, Json.Web)
        };
        if (insight.Simple.Length == 0) throw new AppException(502, "ai_error", "The AI reply was incomplete.");
        await uow.CreateAsync(insight, ct);
        return ToDto(insight);
    }

    private static SlideInsightDto ToDto(SlideInsight i) => new(i.SlideId, i.Language, i.Simple, i.Detailed,
        i.Example, JsonSerializer.Deserialize<List<HighlightItem>>(i.HighlightsJson, Json.Web) ?? []);
}
