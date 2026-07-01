using System.DirectoryServices;
using System.DirectoryServices.AccountManagement;
using System.Runtime.Versioning;

namespace SysAdminX.Services;

[SupportedOSPlatform("windows")]
public sealed class ActiveDirectoryService
{
    private readonly RollingFileLogger _logger;

    public ActiveDirectoryService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public Task<AdEnvironment> GetEnvironmentAsync(CancellationToken ct = default)
        => Task.Run(() => GetEnvironment(), ct);

    private AdEnvironment GetEnvironment()
    {
        var env = new AdEnvironment();
        try
        {
            var domain = System.DirectoryServices.ActiveDirectory.Domain.GetComputerDomain();
            env.IsDomainJoined = true;
            env.DomainName = domain.Name;
            env.ForestName = domain.Forest.Name;
            env.DomainControllers = domain.DomainControllers
                .Cast<System.DirectoryServices.ActiveDirectory.DomainController>()
                .Select(dc => dc.Name)
                .ToList();
            _logger.Info($"AD: connected to domain {env.DomainName}.");
        }
        catch (Exception ex)
        {
            env.IsDomainJoined = false;
            env.Message = "This machine is not joined to an Active Directory domain, or the domain is unreachable. " +
                          "AD queries require a domain-joined machine with network access to a domain controller.";
            _logger.Info($"AD: not domain-joined or unreachable: {ex.Message}");
        }
        return env;
    }

    public Task<List<AdObject>> SearchAsync(string filter, AdObjectType type, int maxResults = 200, CancellationToken ct = default)
        => Task.Run(() => Search(filter, type, maxResults), ct);

    private List<AdObject> Search(string filter, AdObjectType type, int maxResults)
    {
        var results = new List<AdObject>();
        try
        {
            using var root = new DirectoryEntry();
            using var searcher = new DirectorySearcher(root)
            {
                PageSize = 500,
                SizeLimit = maxResults
            };

            var safe = EscapeLdap(filter);
            searcher.Filter = type switch
            {
                AdObjectType.User =>
                    $"(&(objectCategory=person)(objectClass=user)(|(sAMAccountName=*{safe}*)(displayName=*{safe}*)(mail=*{safe}*)))",
                AdObjectType.Group =>
                    $"(&(objectCategory=group)(|(cn=*{safe}*)(sAMAccountName=*{safe}*)))",
                AdObjectType.Computer =>
                    $"(&(objectCategory=computer)(|(cn=*{safe}*)(dNSHostName=*{safe}*)))",
                _ => "(objectClass=*)"
            };

            searcher.PropertiesToLoad.AddRange(["sAMAccountName", "displayName", "mail", "cn", "dNSHostName", "userAccountControl", "whenCreated", "distinguishedName"]);

            foreach (SearchResult result in searcher.FindAll())
            {
                var obj = new AdObject
                {
                    Type = type,
                    Name = GetProp(result, type == AdObjectType.Computer ? "cn" : "displayName")
                           ?? GetProp(result, "cn")
                           ?? GetProp(result, "sAMAccountName")
                           ?? "(unknown)",
                    AccountName = GetProp(result, "sAMAccountName") ?? string.Empty,
                    Email = GetProp(result, "mail") ?? string.Empty,
                    HostName = GetProp(result, "dNSHostName") ?? string.Empty,
                    DistinguishedName = GetProp(result, "distinguishedName") ?? string.Empty
                };

                if (result.Properties.Contains("userAccountControl"))
                {
                    var uac = (int)result.Properties["userAccountControl"][0];
                    obj.IsDisabled = (uac & 0x2) != 0; // ACCOUNTDISABLE
                }

                results.Add(obj);
            }

            _logger.Info($"AD: search '{filter}' ({type}) returned {results.Count} result(s).");
        }
        catch (Exception ex)
        {
            _logger.Error($"AD search failed for '{filter}' ({type}).", ex);
            throw;
        }

        return results.OrderBy(r => r.Name).ToList();
    }

    private static string? GetProp(SearchResult result, string name)
        => result.Properties.Contains(name) && result.Properties[name].Count > 0
            ? result.Properties[name][0]?.ToString()
            : null;

    private static string EscapeLdap(string value)
        => value.Replace("\\", "\\5c").Replace("*", "\\2a").Replace("(", "\\28").Replace(")", "\\29").Replace("\0", "\\00");
}

public enum AdObjectType { User, Group, Computer }

public sealed class AdEnvironment
{
    public bool IsDomainJoined { get; set; }
    public string DomainName { get; set; } = string.Empty;
    public string ForestName { get; set; } = string.Empty;
    public List<string> DomainControllers { get; set; } = [];
    public string Message { get; set; } = string.Empty;
    public string DcSummary => DomainControllers.Count > 0 ? string.Join(", ", DomainControllers) : "--";
}

public sealed class AdObject
{
    public AdObjectType Type { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string HostName { get; set; } = string.Empty;
    public string DistinguishedName { get; set; } = string.Empty;
    public bool IsDisabled { get; set; }
    public string StatusText => IsDisabled ? "Disabled" : "Enabled";
}
