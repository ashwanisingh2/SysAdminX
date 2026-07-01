using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace SysAdminX.Services;

/// <summary>
/// Local AI via Ollama (https://ollama.com). Talks to the Ollama HTTP API on
/// the user's machine — no API key, no cloud, fully private. The user must have
/// Ollama installed and a model pulled (e.g. `ollama pull llama3.2`).
/// </summary>
public sealed class OllamaService
{
    private const string SystemPreamble =
        "You are SysAdminX AI, an assistant for Windows system administrators. " +
        "Give concise, practical, safe troubleshooting steps. When useful, include ready-to-run " +
        "PowerShell or CMD commands in code blocks. Warn before any destructive action.";

    private readonly RollingFileLogger _logger;
    private readonly HttpClient _httpClient;

    public OllamaService(RollingFileLogger logger)
    {
        _logger = logger;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
    }

    public async Task<AiResult> AskAsync(string endpoint, string model, string prompt, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return AiResult.Fail("Enter a question first.");

        var baseUrl = string.IsNullOrWhiteSpace(endpoint) ? "http://localhost:11434" : endpoint.TrimEnd('/');
        var effectiveModel = string.IsNullOrWhiteSpace(model) ? "llama3.2" : model.Trim();

        var payload = new
        {
            model = effectiveModel,
            stream = false,
            system = SystemPreamble,
            prompt
        };

        try
        {
            _logger.Info($"Ollama: sending request (model {effectiveModel}).");
            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync($"{baseUrl}/api/generate", content, ct).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
                return AiResult.Fail($"Ollama error (HTTP {(int)response.StatusCode}). Is the model '{effectiveModel}' pulled? Try: ollama pull {effectiveModel}");

            using var doc = JsonDocument.Parse(body);
            var text = doc.RootElement.TryGetProperty("response", out var r) ? r.GetString() : null;
            if (string.IsNullOrWhiteSpace(text))
                return AiResult.Fail("Ollama returned an empty response.");

            _logger.Info("Ollama: response received.");
            return AiResult.Ok(text);
        }
        catch (HttpRequestException)
        {
            return AiResult.Fail($"Could not reach Ollama at {baseUrl}. Make sure Ollama is installed and running (ollama serve).");
        }
        catch (TaskCanceledException)
        {
            return AiResult.Fail("Ollama request timed out. Local models can be slow on first load.");
        }
        catch (Exception ex)
        {
            _logger.Error("Ollama request failed.", ex);
            return AiResult.Fail($"Request failed: {ex.Message}");
        }
    }

    public async Task<AiResult> TestAsync(string endpoint, string model, CancellationToken ct = default)
    {
        var baseUrl = string.IsNullOrWhiteSpace(endpoint) ? "http://localhost:11434" : endpoint.TrimEnd('/');
        try
        {
            using var response = await _httpClient.GetAsync($"{baseUrl}/api/tags", ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return AiResult.Fail($"Ollama responded with HTTP {(int)response.StatusCode}.");

            var body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(body);
            var models = new List<string>();
            if (doc.RootElement.TryGetProperty("models", out var arr))
                foreach (var m in arr.EnumerateArray())
                    if (m.TryGetProperty("name", out var n)) models.Add(n.GetString() ?? "");

            var list = models.Count > 0 ? string.Join(", ", models) : "(none pulled yet)";
            return AiResult.Ok($"Connected to Ollama. Installed models: {list}");
        }
        catch (Exception ex)
        {
            return AiResult.Fail($"Could not reach Ollama at {baseUrl}: {ex.Message}");
        }
    }
}

/// <summary>Shared AI result type used by online providers.</summary>
public sealed class AiResult
{
    public bool Success { get; private init; }
    public string Text { get; private init; } = string.Empty;
    public static AiResult Ok(string text) => new() { Success = true, Text = text };
    public static AiResult Fail(string text) => new() { Success = false, Text = text };
}
