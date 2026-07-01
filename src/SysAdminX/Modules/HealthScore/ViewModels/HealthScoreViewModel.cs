using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.HealthScore.ViewModels;

public sealed class HealthScoreViewModel : ObservableObject, IModuleMetadata
{
    private readonly HealthScoreService _service;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private string _statusMessage = "Computing your system health score...";
    private int _totalScore;
    private string _rating = "--";

    public HealthScoreViewModel(HealthScoreService service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        Factors = [];
        Suggestions = [];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        _ = RefreshAsync();
    }

    public ObservableCollection<HealthFactor> Factors { get; }
    public ObservableCollection<string> Suggestions { get; }
    public AsyncRelayCommand RefreshCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set { if (SetProperty(ref _isBusy, value)) RefreshCommand.RaiseCanExecuteChanged(); }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    public int TotalScore
    {
        get => _totalScore;
        private set { if (SetProperty(ref _totalScore, value)) OnPropertyChanged(nameof(ScoreText)); }
    }

    public string ScoreText => $"{TotalScore}";
    public string Rating { get => _rating; private set => SetProperty(ref _rating, value); }

    private async Task RefreshAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Analyzing CPU, memory, disk, updates, and SMART...";
            var score = await _service.ComputeAsync();

            TotalScore = score.Total;
            Rating = score.Rating;

            Factors.Clear();
            foreach (var f in score.Factors) Factors.Add(f);

            Suggestions.Clear();
            foreach (var s in score.Suggestions) Suggestions.Add(s);

            StatusMessage = $"Health score: {score.Total}/100 — {score.Rating}.";
        }
        catch (Exception ex) { StatusMessage = $"Failed: {ex.Message}"; _logger.Error("Health score failed.", ex); }
        finally { IsBusy = false; }
    }

    public string Id => "HealthScore";
    public string Title => "HealthScore";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "HealthScore module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
