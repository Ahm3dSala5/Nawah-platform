using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Nawah.Domain.Entities;
using Nawah.Domain.Enums;

namespace Nawah.Application.Generation;

public record QuestionOption(string Text, string Why);

public record GenerateQuestionsRequest(
    List<QuestionType>? Types,
    Difficulty? Difficulty,
    [RegularExpression("ar|en")] string? Language,
    [Range(1, 10)] int PerSlide = 3,
    [Range(1, 1000)] int? FromSlide = null,
    [Range(1, 1000)] int? ToSlide = null);

public record QuestionDto(Guid Id, Guid LectureId, Guid SlideId, int SlideNumber, QuestionType Type,
    Difficulty Difficulty, string Text, List<string> Options, string Topic)
{
    public static QuestionDto From(Question q, int slideNumber) => new(q.Id, q.LectureId, q.SlideId, slideNumber,
        q.Type, q.Difficulty, q.Text, Json.Options(q.OptionsJson).Select(o => o.Text).ToList(), q.Topic);
}

public static class Json
{
    public static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public static List<QuestionOption> Options(string json) =>
        JsonSerializer.Deserialize<List<QuestionOption>>(json, Web) ?? [];

    // Models sometimes wrap JSON in prose or code fences.
    public static JsonDocument ParseArray(string reply)
    {
        var start = reply.IndexOf('[');
        var end = reply.LastIndexOf(']');
        if (start < 0 || end <= start) throw new JsonException("The AI reply did not contain a JSON array.");
        return JsonDocument.Parse(reply[start..(end + 1)]);
    }

    public static string Text(this JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()!.Trim()
            : "";
}
