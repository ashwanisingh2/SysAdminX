namespace SysAdminX.Models;

public enum AiProvider
{
    Offline,
    Gemini,
    Ollama
}

public sealed class AppSettings
{
    public bool OfflineMode { get; set; }
    public string Theme { get; set; } = "Dark";
    public string Language { get; set; } = "English";
    public bool SkipNetworkDiagnosticsInOfflineMode { get; set; } = true;

    // ── AI Assistant ──────────────────────────────────────────────────────────
    public AiProvider AiProvider { get; set; } = AiProvider.Offline;

    /// <summary>Gemini API key encrypted with Windows DPAPI (Base64). Never stored as plain text.</summary>
    public string? GeminiApiKeyProtected { get; set; }

    public string GeminiModel { get; set; } = "gemini-1.5-flash";

    // ── Ollama (local, no key) ──────────────────────────────────────────────────
    public string OllamaEndpoint { get; set; } = "http://localhost:11434";
    public string OllamaModel { get; set; } = "llama3.2";
}
