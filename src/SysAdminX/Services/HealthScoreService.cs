using SysAdminX.Models;

namespace SysAdminX.Services;

/// <summary>
/// Aggregates Windows Health data into a single 0-100 score with weighted
/// factors and actionable suggestions. Reuses the existing health/disk services.
/// </summary>
public sealed class HealthScoreService
{
    private readonly WindowsHealthService _healthService;
    private readonly DiskHealthService _diskHealthService;
    private readonly RollingFileLogger _logger;

    public HealthScoreService(WindowsHealthService healthService, DiskHealthService diskHealthService, RollingFileLogger logger)
    {
        _healthService = healthService;
        _diskHealthService = diskHealthService;
        _logger = logger;
    }

    public async Task<HealthScore> ComputeAsync(CancellationToken ct = default)
    {
        var score = new HealthScore();
        var snapshot = await _healthService.GetSnapshotAsync(ct).ConfigureAwait(false);

        // CPU (weight 20): lower is better.
        var cpuScore = ScoreFromUsage(snapshot.CpuUsagePercent);
        score.Factors.Add(new HealthFactor("CPU load", cpuScore, 20, $"{snapshot.CpuUsagePercent:0}% in use"));
        if (snapshot.CpuUsagePercent >= 85)
            score.Suggestions.Add("CPU is under heavy load. Check Process Monitor for a runaway process.");

        // RAM (weight 20).
        var ramScore = ScoreFromUsage(snapshot.MemoryUsagePercent);
        score.Factors.Add(new HealthFactor("Memory", ramScore, 20, $"{snapshot.MemoryUsagePercent:0}% in use"));
        if (snapshot.MemoryUsagePercent >= 85)
            score.Suggestions.Add("Memory usage is high. Close unused apps or add RAM.");

        // Disk free (weight 25): worst drive counts.
        var worstFree = snapshot.Drives.Count > 0 ? snapshot.Drives.Min(d => d.FreePercent) : 100;
        var diskScore = ScoreFromFree(worstFree);
        score.Factors.Add(new HealthFactor("Disk space", diskScore, 25, $"Lowest free: {worstFree:0}%"));
        if (worstFree < 15)
            score.Suggestions.Add("A drive is low on space. Run System Cleanup to reclaim space.");

        // Pending updates (weight 20).
        var updates = snapshot.PendingWindowsUpdates ?? 0;
        var updateScore = updates == 0 ? 100 : updates <= 5 ? 80 : updates <= 20 ? 55 : 25;
        score.Factors.Add(new HealthFactor("Windows Updates", updateScore, 20,
            snapshot.PendingWindowsUpdates is null ? "Unknown" : $"{updates} pending"));
        if (updates > 0)
            score.Suggestions.Add($"{updates} Windows update(s) pending. Install them to stay secure.");

        // Disk SMART (weight 15).
        var diskStatuses = await _diskHealthService.GetSmartStatusesAsync(ct).ConfigureAwait(false);
        var hasFail = diskStatuses.Any(d => d.Status == DiagnosticStatus.Fail);
        var hasWarn = diskStatuses.Any(d => d.Status == DiagnosticStatus.Warn);
        var smartScore = hasFail ? 0 : hasWarn ? 60 : 100;
        score.Factors.Add(new HealthFactor("Disk health (SMART)", smartScore, 15,
            hasFail ? "Failure predicted" : hasWarn ? "Warning" : "Healthy"));
        if (hasFail)
            score.Suggestions.Add("A disk reports predicted failure. Back up important data immediately.");

        // Weighted total.
        var totalWeight = score.Factors.Sum(f => f.Weight);
        var weighted = score.Factors.Sum(f => f.Score * f.Weight);
        score.Total = totalWeight > 0 ? (int)Math.Round((double)weighted / totalWeight) : 0;

        if (score.Suggestions.Count == 0)
            score.Suggestions.Add("No issues detected. This system looks healthy.");

        _logger.Info($"HealthScore: computed {score.Total}/100 ({score.Rating}).");
        return score;
    }

    private static int ScoreFromUsage(double usage)
        => usage >= 95 ? 10 : usage >= 85 ? 40 : usage >= 70 ? 70 : usage >= 50 ? 88 : 100;

    private static int ScoreFromFree(double freePercent)
        => freePercent < 5 ? 10 : freePercent < 15 ? 45 : freePercent < 25 ? 75 : 100;
}

public sealed class HealthScore
{
    public int Total { get; set; }
    public List<HealthFactor> Factors { get; } = [];
    public List<string> Suggestions { get; } = [];

    public string Rating => Total >= 85 ? "Excellent" : Total >= 70 ? "Good" : Total >= 50 ? "Fair" : "Needs attention";
    public string TotalDisplay => $"{Total}";
}

public sealed class HealthFactor
{
    public HealthFactor(string name, int score, int weight, string detail)
    {
        Name = name; Score = score; Weight = weight; Detail = detail;
    }
    public string Name { get; }
    public int Score { get; }
    public int Weight { get; }
    public string Detail { get; }
    public string ScoreDisplay => $"{Score}/100";
}
