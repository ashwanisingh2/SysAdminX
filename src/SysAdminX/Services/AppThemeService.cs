using System.Windows;
using System.Windows.Media;

namespace SysAdminX.Services;

public sealed class AppThemeService
{
    private readonly RollingFileLogger _logger;

    public AppThemeService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public event Action<bool>? ThemeChanged;

    public bool IsDark { get; private set; } = true;

    public void ApplyTheme(string theme)
        => ApplyTheme(theme.Equals("Dark", StringComparison.OrdinalIgnoreCase));

    public void ApplyTheme(bool dark)
    {
        IsDark = dark;

        var resources = Application.Current.Resources;
        if (dark)
        {
            resources["AppBackgroundBrush"] = Brush("#0F1117");
            resources["SidebarBackgroundBrush"] = Brush("#111827");
            resources["CardBackgroundBrush"] = Brush("#1A2232");
            resources["CardHoverBrush"] = Brush("#223047");
            resources["TextPrimaryBrush"] = Brush("#F8FAFC");
            resources["TextSecondaryBrush"] = Brush("#AEB8C8");
            resources["BorderSubtleBrush"] = Brush("#2B3548");
            resources["InputBackgroundBrush"] = Brush("#111827");
        }
        else
        {
            resources["AppBackgroundBrush"] = Brush("#F5F7FB");
            resources["SidebarBackgroundBrush"] = Brush("#FFFFFF");
            resources["CardBackgroundBrush"] = Brush("#FFFFFF");
            resources["CardHoverBrush"] = Brush("#EEF4FF");
            resources["TextPrimaryBrush"] = Brush("#111827");
            resources["TextSecondaryBrush"] = Brush("#4B5563");
            resources["BorderSubtleBrush"] = Brush("#D9E2F2");
            resources["InputBackgroundBrush"] = Brush("#FFFFFF");
        }

        _logger.Info($"Theme applied: {(dark ? "Dark" : "Light")}");
        ThemeChanged?.Invoke(dark);
    }

    private static SolidColorBrush Brush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}
