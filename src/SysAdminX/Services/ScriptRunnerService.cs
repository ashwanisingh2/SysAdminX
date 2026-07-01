using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SysAdminX.Services
{
    public class ScriptRunnerService : IScriptRunnerService
    {
        private readonly RollingFileLogger _logger;

        public ScriptRunnerService(RollingFileLogger logger)
        {
            _logger = logger;
        }

        public async Task<string> RunScriptAsync(string scriptContent, CancellationToken cancellationToken)
        {
            var tempFile = Path.Combine(Path.GetTempPath(), $"sysadminx_{Guid.NewGuid()}.ps1");
            await File.WriteAllTextAsync(tempFile, scriptContent, cancellationToken);
            
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{tempFile}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            
            using var process = new Process { StartInfo = psi };
            try
            {
                process.Start();
                
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(60));
                
                var outputTask = process.StandardOutput.ReadToEndAsync();
                var errorTask = process.StandardError.ReadToEndAsync();
                
                await process.WaitForExitAsync(cts.Token);
                
                var output = await outputTask;
                var error = await errorTask;
                
                if (!string.IsNullOrWhiteSpace(error))
                {
                    _logger.Error($"Script error: {error}");
                }
                
                return output;
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited)
                {
                    process.Kill(true);
                }
                throw;
            }
            finally
            {
                try { File.Delete(tempFile); } catch { }
            }
        }
    }
}
