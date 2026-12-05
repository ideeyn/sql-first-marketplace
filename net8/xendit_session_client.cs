// Sanitized reference service: typed Xendit Payment Session client + webhook token guard

using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace marketplace.shared.services;

public static class xendit_service
{
    private static readonly HttpClient _http = new();

    public static bool xendit_token_invalid(this HttpRequest request)
    {
        string expectedToken = GLOBAL.XenditWebhookToken(request.is_dev());
        if (string.IsNullOrWhiteSpace(expectedToken)) return true;

        string? headerToken = request.Headers["x-callback-token"].FirstOrDefault();
        if (string.IsNullOrEmpty(headerToken)) return true;

        return !CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(headerToken),
            Encoding.UTF8.GetBytes(expectedToken)
        );
    }

    public static async Task<xendit_session_response?> create_session(
        string secretKey,
        xendit_session_request payload,
        CancellationToken ct)
    {
        string raw = secretKey.EndsWith(':') ? secretKey : $"{secretKey}:";
        string auth = Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.xendit.co/sessions");
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var res = await _http.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode) return null;

        string body = await res.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<xendit_session_response>(body);
    }
}
