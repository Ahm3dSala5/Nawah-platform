using System.Net.Http.Json;
using System.Text.Json;
using FinalQ.Application.Abstractions;
using FinalQ.Application.Common;

namespace FinalQ.Infrastructure.Security;

public class GoogleTokenVerifier(HttpClient http, AppOptions app) : IGoogleTokenVerifier
{
    public async Task<GoogleUser?> VerifyAsync(string idToken, CancellationToken ct = default)
    {
        if (app.GoogleClientId.Length == 0) return null;
        using var response = await http.GetAsync(
            "https://oauth2.googleapis.com/tokeninfo?id_token=" + Uri.EscapeDataString(idToken), ct);
        if (!response.IsSuccessStatusCode) return null;
        var token = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        string Claim(string name) => token.TryGetProperty(name, out var v) ? v.ToString() : "";
        if (Claim("aud") != app.GoogleClientId || Claim("email_verified") != "true" || Claim("email") == "")
            return null;
        return new GoogleUser(Claim("email"), Claim("name") is { Length: > 0 } n ? n : Claim("email"));
    }
}
