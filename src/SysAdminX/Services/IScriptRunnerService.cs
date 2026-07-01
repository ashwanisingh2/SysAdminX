using System.Threading;
using System.Threading.Tasks;

namespace SysAdminX.Services
{
    public interface IScriptRunnerService
    {
        Task<string> RunScriptAsync(string scriptContent, CancellationToken cancellationToken);
    }
}
