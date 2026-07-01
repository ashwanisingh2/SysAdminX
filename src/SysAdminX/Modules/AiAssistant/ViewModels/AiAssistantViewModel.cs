using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Models;
using SysAdminX.Services;

namespace SysAdminX.Modules.AiAssistant.ViewModels;

public sealed class AiAssistantViewModel : ObservableObject, IModuleMetadata
{
    private readonly AiAssistantService _assistant;
    private readonly SettingsService _settingsService;
    private readonly GeminiService _geminiService;
    private readonly OllamaService _ollamaService;
    private readonly RollingFileLogger _logger;

    private string _question = string.Empty;
    private string _answer = "Ask about a Windows problem to get troubleshooting steps. Offline works with no internet; activate Gemini or Ollama below for smarter answers.";
    private string _commandIntent = string.Empty;
    private bool _isThinking;

    // Provider selection: 0 = Offline, 1 = Gemini, 2 = Ollama
    private int _providerIndex;

    // Gemini config
    private string _geminiApiKey = string.Empty;
    private string _geminiModel;
    private string _geminiStatus = string.Empty;

    // Ollama config
    private string _ollamaEndpoint;
    private string _ollamaModel;
    private string _ollamaStatus = string.Empty;

    public AiAssistantViewModel(
        AiAssistantService assistant,
        SettingsService settingsService,
        GeminiService geminiService,
        OllamaService ollamaService,
        RollingFileLogger logger)
    {
        _assistant = assistant;
        _settingsService = settingsService;
        _geminiService = geminiService;
        _ollamaService = ollamaService;
        _logger = logger;

        Steps = [];
        SuggestedCommands = [];
        GeneratedCommands = [];
        Providers = ["Offline (no internet, no key)", "Google Gemini (cloud, API key)", "Ollama (local, no key)"];

        _geminiModel = _settingsService.Settings.GeminiModel;
        _ollamaEndpoint = _settingsService.Settings.OllamaEndpoint;
        _ollamaModel = _settingsService.Settings.OllamaModel;
        _providerIndex = _settingsService.Settings.AiProvider switch
        {
            AiProvider.Gemini => 1,
            AiProvider.Ollama => 2,
            _ => 0
        };
        _geminiApiKey = _settingsService.HasGeminiApiKey ? "••••••••••••••••" : string.Empty;
        _geminiStatus = _settingsService.HasGeminiApiKey ? "A Gemini key is saved (encrypted)." : "No Gemini key saved yet.";

        AskCommand = new AsyncRelayCommand(AskAsync, () => !IsThinking && !string.IsNullOrWhiteSpace(Question));
        GenerateCommand = new RelayCommand(Generate, () => !string.IsNullOrWhiteSpace(CommandIntent));
        CopyCommand = new RelayCommand(param => CopyToClipboard(param as string));
        SaveGeminiCommand = new RelayCommand(SaveGemini);
        ClearGeminiCommand = new RelayCommand(ClearGemini);
        TestGeminiCommand = new AsyncRelayCommand(TestGeminiAsync, () => !IsThinking);
        SaveOllamaCommand = new RelayCommand(SaveOllama);
        TestOllamaCommand = new AsyncRelayCommand(TestOllamaAsync, () => !IsThinking);
    }

    public ObservableCollection<string> Steps { get; }
    public ObservableCollection<string> SuggestedCommands { get; }
    public ObservableCollection<GeneratedCommand> GeneratedCommands { get; }
    public ObservableCollection<string> Providers { get; }

    public AsyncRelayCommand AskCommand { get; }
    public RelayCommand GenerateCommand { get; }
    public RelayCommand CopyCommand { get; }
    public RelayCommand SaveGeminiCommand { get; }
    public RelayCommand ClearGeminiCommand { get; }
    public AsyncRelayCommand TestGeminiCommand { get; }
    public RelayCommand SaveOllamaCommand { get; }
    public AsyncRelayCommand TestOllamaCommand { get; }

    public bool OfflineMode => _assistant.OfflineMode;

    public int ProviderIndex
    {
        get => _providerIndex;
        set
        {
            if (SetProperty(ref _providerIndex, value))
            {
                _settingsService.Settings.AiProvider = value switch
                {
                    1 => AiProvider.Gemini,
                    2 => AiProvider.Ollama,
                    _ => AiProvider.Offline
                };
                _settingsService.Save();
                OnPropertyChanged(nameof(ModeText));
                OnPropertyChanged(nameof(IsGeminiSelected));
                OnPropertyChanged(nameof(IsOllamaSelected));
            }
        }
    }

    public bool IsGeminiSelected => ProviderIndex == 1;
    public bool IsOllamaSelected => ProviderIndex == 2;

    public string ModeText
    {
        get
        {
            if (OfflineMode && ProviderIndex != 0)
                return "Offline Mode is ON in Settings, so answers stay local regardless of provider.";
            return ProviderIndex switch
            {
                1 => _settingsService.HasGeminiApiKey
                    ? $"Online: Google Gemini ({_settingsService.Settings.GeminiModel}) active."
                    : "Gemini selected but no key saved — answers stay local until you activate a key.",
                2 => $"Local: Ollama ({_settingsService.Settings.OllamaModel}) at {_settingsService.Settings.OllamaEndpoint}.",
                _ => "Offline: local rule-based knowledge base. No internet or key required."
            };
        }
    }

    public bool IsThinking
    {
        get => _isThinking;
        private set
        {
            if (SetProperty(ref _isThinking, value))
            {
                AskCommand.RaiseCanExecuteChanged();
                TestGeminiCommand.RaiseCanExecuteChanged();
                TestOllamaCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string Question
    {
        get => _question;
        set { if (SetProperty(ref _question, value)) AskCommand.RaiseCanExecuteChanged(); }
    }

    public string Answer { get => _answer; private set => SetProperty(ref _answer, value); }

    public string CommandIntent
    {
        get => _commandIntent;
        set { if (SetProperty(ref _commandIntent, value)) GenerateCommand.RaiseCanExecuteChanged(); }
    }

    // Gemini bindings
    public string GeminiApiKey { get => _geminiApiKey; set => SetProperty(ref _geminiApiKey, value); }
    public string GeminiModel { get => _geminiModel; set => SetProperty(ref _geminiModel, value); }
    public string GeminiStatus { get => _geminiStatus; private set => SetProperty(ref _geminiStatus, value); }

    // Ollama bindings
    public string OllamaEndpoint { get => _ollamaEndpoint; set => SetProperty(ref _ollamaEndpoint, value); }
    public string OllamaModel { get => _ollamaModel; set => SetProperty(ref _ollamaModel, value); }
    public string OllamaStatus { get => _ollamaStatus; private set => SetProperty(ref _ollamaStatus, value); }

    // ── Ask (routes online or offline) ────────────────────────────────────────

    private async Task AskAsync()
    {
        try
        {
            IsThinking = true;
            Steps.Clear();
            SuggestedCommands.Clear();

            if (_assistant.IsOnlineActive)
            {
                Answer = ProviderIndex == 2 ? "Thinking with Ollama..." : "Thinking with Gemini...";
                var response = await _assistant.AskOnlineAsync(Question);
                Answer = response.Answer;
                foreach (var c in response.Commands) SuggestedCommands.Add(c);
            }
            else
            {
                var response = _assistant.Ask(Question);
                Answer = response.Answer;
                foreach (var s in response.Steps) Steps.Add(s);
                foreach (var c in response.Commands) SuggestedCommands.Add(c);
            }
        }
        catch (Exception ex)
        {
            Answer = $"Something went wrong: {ex.Message}";
            _logger.Error("AI Assistant ask failed.", ex);
        }
        finally { IsThinking = false; }
    }

    private void Generate()
    {
        var commands = _assistant.GenerateCommands(CommandIntent);
        GeneratedCommands.Clear();
        foreach (var c in commands) GeneratedCommands.Add(c);
    }

    // ── Gemini key management ──────────────────────────────────────────────────

    private void SaveGemini()
    {
        if (!GeminiApiKey.Contains('•') && !string.IsNullOrWhiteSpace(GeminiApiKey))
        {
            _settingsService.SetGeminiApiKey(GeminiApiKey);
            GeminiApiKey = "••••••••••••••••";
        }
        else if (string.IsNullOrWhiteSpace(GeminiApiKey))
        {
            GeminiStatus = "Enter a key before saving.";
            return;
        }

        _settingsService.Settings.GeminiModel = string.IsNullOrWhiteSpace(GeminiModel) ? "gemini-1.5-flash" : GeminiModel.Trim();
        _settingsService.Save();
        ProviderIndex = 1;
        GeminiStatus = OfflineMode
            ? "Key saved — but Offline Mode is ON in Settings; turn it off to use online answers."
            : "Gemini key saved (encrypted) and activated.";
        OnPropertyChanged(nameof(ModeText));
    }

    private void ClearGemini()
    {
        _settingsService.SetGeminiApiKey(null);
        GeminiApiKey = string.Empty;
        GeminiStatus = "Gemini key removed.";
        if (ProviderIndex == 1) ProviderIndex = 0;
        OnPropertyChanged(nameof(ModeText));
    }

    private async Task TestGeminiAsync()
    {
        try
        {
            IsThinking = true;
            GeminiStatus = "Testing connection to Gemini...";
            var key = GeminiApiKey.Contains('•') ? _settingsService.GetGeminiApiKey() : GeminiApiKey;
            if (string.IsNullOrWhiteSpace(key)) { GeminiStatus = "Enter or save a key first."; return; }
            var model = string.IsNullOrWhiteSpace(GeminiModel) ? "gemini-1.5-flash" : GeminiModel.Trim();
            var result = await _geminiService.TestAsync(key, model);
            GeminiStatus = result.Text;
        }
        catch (Exception ex) { GeminiStatus = $"Test failed: {ex.Message}"; }
        finally { IsThinking = false; }
    }

    // ── Ollama config ──────────────────────────────────────────────────────────

    private void SaveOllama()
    {
        _settingsService.Settings.OllamaEndpoint = string.IsNullOrWhiteSpace(OllamaEndpoint) ? "http://localhost:11434" : OllamaEndpoint.Trim();
        _settingsService.Settings.OllamaModel = string.IsNullOrWhiteSpace(OllamaModel) ? "llama3.2" : OllamaModel.Trim();
        _settingsService.Save();
        ProviderIndex = 2;
        OllamaStatus = OfflineMode
            ? "Saved — but Offline Mode is ON in Settings; turn it off to use Ollama."
            : "Ollama settings saved and activated.";
        OnPropertyChanged(nameof(ModeText));
    }

    private async Task TestOllamaAsync()
    {
        try
        {
            IsThinking = true;
            OllamaStatus = "Testing connection to Ollama...";
            var endpoint = string.IsNullOrWhiteSpace(OllamaEndpoint) ? "http://localhost:11434" : OllamaEndpoint.Trim();
            var result = await _ollamaService.TestAsync(endpoint, OllamaModel);
            OllamaStatus = result.Text;
        }
        catch (Exception ex) { OllamaStatus = $"Test failed: {ex.Message}"; }
        finally { IsThinking = false; }
    }

    private void CopyToClipboard(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try { System.Windows.Clipboard.SetText(text); _logger.Info("AI Assistant: command copied."); }
        catch (Exception ex) { _logger.Warn($"Clipboard copy failed: {ex.Message}"); }
    }

    public string Id => "AiAssistant";
    public string Title => "AiAssistant";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "AiAssistant module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
