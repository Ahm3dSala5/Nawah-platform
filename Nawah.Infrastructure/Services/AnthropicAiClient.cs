using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Nawah.Application.Abstractions;
using Nawah.Application.Common;

namespace Nawah.Infrastructure.Services;

public class AnthropicAiClient(HttpClient http, IConfiguration config) : IAiClient
{
    public async Task<string> CompleteAsync(string system, IReadOnlyList<AiTurn> turns, AiImage? image = null,
        int maxTokens = 4096, CancellationToken ct = default)
    {
        var key = config["Ai:ApiKey"];
        if (string.IsNullOrEmpty(key))
            throw new AppException(503, "ai_not_configured", "The AI provider is not configured.");

        // An image, when given, is attached to the last turn.
        var messages = turns.Select((t, i) => new
        {
            role = t.Role,
            content = image is not null && i == turns.Count - 1
                ? (object)new object[]
                {
                    new
                    {
                        type = "image",
                        source = new { type = "base64", media_type = image.MediaType, data = Convert.ToBase64String(image.Data) }
                    },
                    new { type = "text", text = t.Text }
                }
                : t.Text
        }).ToArray();
        var body = new { model = config["Ai:Model"], max_tokens = maxTokens, system, messages };

        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages")
            {
                Content = JsonContent.Create(body)
            };
            request.Headers.Add("x-api-key", key);
            request.Headers.Add("anthropic-version", "2023-06-01");
            using var response = await http.SendAsync(request, ct);

            var status = (int)response.StatusCode;
            if ((status == 429 || status >= 500) && attempt < 4)
            {
                await Task.Delay(TimeSpan.FromSeconds(5 * attempt), ct);
                continue;
            }
            if (!response.IsSuccessStatusCode)
                throw new AppException(502, "ai_error", $"The AI provider returned status {status}.");

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            // A cut-off reply would silently lose content.
            if (json.RootElement.GetProperty("stop_reason").GetString() == "max_tokens")
                throw new AppException(502, "ai_truncated", "The AI reply was too long. Try a smaller request.");
            return string.Concat(json.RootElement.GetProperty("content").EnumerateArray()
                .Where(b => b.GetProperty("type").GetString() == "text")
                .Select(b => b.GetProperty("text").GetString()));
        }
    }
}
