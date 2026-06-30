using System.Diagnostics;
using System.Security.Principal;

namespace SysAdminX.Services;

public sealed class AdminPrivilegeService
{
    private readonly RollingFileLogger _logger;

    public AdminPrivilegeService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public bool IsRunningAsAdministrator
    {
        get
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch (Exception ex)
            {
                _logger.Warn($"Could not determine administrator status: {ex.Message}");
                return false;
            }
        }
    }

    public bool TryRelaunchAsAdministrator()
    {
        try
        {
            var executablePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(executablePath))
            {
                _logger.Warn("Cannot relaunch elevated because Environment.ProcessPath is empty.");
                return false;
            }

            var startInfo = new ProcessStartInfo(executablePath)
            {
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = AppContext.BaseDirectory
            };

            Process.Start(startInfo);
            _logger.Info("Requested elevated SysAdminX relaunch.");
            return true;
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            _logger.Info("User cancelled elevated relaunch prompt.");
            return false;
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to relaunch SysAdminX as administrator.", ex);
            return false;
        }
    }
}
