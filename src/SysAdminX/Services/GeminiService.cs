using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace SysAdminX.Services;

/// <summary>
/// Google Gemini (Generative Language API) client. Uses the stable v1beta
/// generateContent endpoint. The API key is supplied per-call from the
/// decrypted settings value and is never logged.
/// </summary>
public sealed class GeminiService
{
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";
    private const string SystemPreamble =
        "You are SysAdminX AI, an assistant for Windows system administrators. " +
        "Give concise, practical, safe troubleshooting steps. When useful, include ready-to-run " +
        "PowerShell or CMD commands in code blocks. Warn before any destructive action.";

    private readonly RollingFileLogger _logger;
    private readonly HttpClient _httpClient;

    public GeminiService(RollingFileLogger logger)
    {
        _logger = logger;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
    }

    public async Task<GeminiResult> AskAsync(string apiKey, string model, string prompt, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            return GeminiResult.Fail("No API key configured. Add your Gemini API key and activate it first.");
        if (string.IsNullOrWhiteSpace(prompt))
            return GeminiResult.Fail("Enter a question first.");

        var effectiveModel = string.IsNullOrWhiteSpace(model) ? "gemini-1.5-flash" : model.Trim();
        var url = $"{BaseUrl}/{effectiveModel}:generateContent?key={Uri.EscapeDataString(apiKey)}";

        var payload = new
        {
            system_instruction = new { parts = new[] { new { text = SystemPreamble } } },
            contents = new[]
            {
                new { role = "user", parts = new[] { new { text = prompt } } }
            }
        };

        try
        {
            _logger.Info($"Gemini: sending request (model {effectiveModel}).");
            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(url, content, ct).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var message = ExtractApiError(body) ?? $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
                _logger.Warn($"Gemini: request failed ({(int)response.StatusCode}).");
                return GeminiResult.Fail($"Gemini error: {message}");
            }

            var answer = ExtractAnswer(body);
            if (string.IsNullOrWhiteSpace(answer))
                return GeminiResult.Fail("Gemini returned an empty response. The prompt may have been blocked by safety filters.");

            _logger.Info("Gemini: response received.");
            return GeminiResult.Ok(answer);
        }
        catch (TaskCanceledException)
        {
            return GeminiResult.Fail("Request timed out. Check your internet connection.");
        }
        catch (Exception ex)
        {
            _logger.Error("Gemini request failed.", ex);
            return GeminiResult.Fail($"Request failed: {ex.Message}");
        }
    }

    /// <summary>Lightweight connectivity/key check.</summary>
    public async Task<GeminiResult> TestAsync(string apiKey, string model, CancellationToken ct = default)
    {
        var result = await AskAsync(apiKey, model, "Reply with the single word: OK", ct).ConfigureAwait(false);
        return result.Success
            ? GeminiResult.Ok("Connection successful. Your Gemini key is working.")
            : result;
    }

    private static string? ExtractAnswer(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var candidates = doc.RootElement.GetProperty("candidates");
            if (candidates.GetArrayLength() == 0) return null;

            var parts = candidates[0].GetProperty("content").GetProperty("parts");
            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var text))
                    sb.Append(text.GetString());
            }
            return sb.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static string? ExtractApiError(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message))
                return message.GetString();
        }
        catch { /* ignore parse errors */ }
        return null;
    }
}

public sealed class GeminiResult
{
    public bool Success { get; private init; }
    public string Text { get; private init; } = string.Empty;

    public static GeminiResult Ok(string text) => new() { Success = true, Text = text };
    public static GeminiResult Fail(string text) => new() { Success = false, Text = text };
}
