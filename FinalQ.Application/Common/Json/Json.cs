using System.Text.Json;
using FinalQ.Application.Generation;

namespace FinalQ.Application.Generation;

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

    public static JsonDocument ParseObject(string reply)
    {
        var start = reply.IndexOf('{');
        var end = reply.LastIndexOf('}');
        if (start < 0 || end <= start) throw new JsonException("The AI reply did not contain a JSON object.");
        return JsonDocument.Parse(reply[start..(end + 1)]);
    }

    public static string Text(this JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()!.Trim()
            : "";
}
