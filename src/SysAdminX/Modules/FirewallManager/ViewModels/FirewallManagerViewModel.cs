using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.FirewallManager.ViewModels
{
    public class FirewallRule : ObservableObject
    {
        private string _name = string.Empty;
        public string Name { get => _name; set => SetProperty(ref _name, value); }

        private string _group = string.Empty;
        public string Group { get => _group; set => SetProperty(ref _group, value); }

        private string _profile = string.Empty;
        public string Profile { get => _profile; set => SetProperty(ref _profile, value); }

        private bool _enabled;
        public bool Enabled { get => _enabled; set => SetProperty(ref _enabled, value); }

        private string _action = string.Empty;
        public string Action { get => _action; set => SetProperty(ref _action, value); }

        private string _direction = string.Empty;
        public string Direction { get => _direction; set => SetProperty(ref _direction, value); }

        private string _localPorts = string.Empty;
        public string LocalPorts { get => _localPorts; set => SetProperty(ref _localPorts, value); }
        
        private string _protocol = string.Empty;
        public string Protocol { get => _protocol; set => SetProperty(ref _protocol, value); }
    }

    public class FirewallManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "firewall";
        public string Title => "FirewallManager";
        public string IconGlyph => "\uE1E2";
        public string Category => "Security";
        public string Description => "Manage Windows Firewall Rules.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 120;
        public RiskLevel Risk => RiskLevel.Medium;

        public ObservableCollection<FirewallRule> Rules { get; } = new ObservableCollection<FirewallRule>();

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public ICommand LoadRulesCommand { get; }

        public FirewallManagerViewModel()
        {
            LoadRulesCommand = new AsyncRelayCommand(LoadRulesAsync);
            _ = LoadRulesAsync();
        }

        private async Task LoadRulesAsync()
        {
            IsLoading = true;
            Rules.Clear();

            try
            {
                var list = await Task.Run(() =>
                {
                    var resultList = new List<FirewallRule>();
                    Type? type = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
                    if (type != null)
                    {
                        dynamic? fwPolicy2 = Activator.CreateInstance(type);
                        if (fwPolicy2 != null)
                        {
                            foreach (dynamic rule in fwPolicy2.Rules)
                            {
                                try
                                {
                                    string name = rule.Name ?? "";
                                    string group = rule.Grouping ?? "";
                                    bool enabled = rule.Enabled;
                                    string action = rule.Action == 1 ? "Allow" : "Block";
                                    string direction = rule.Direction == 1 ? "Inbound" : "Outbound";
                                    string localPorts = rule.LocalPorts ?? "";
                                    string protocol = rule.Protocol.ToString();

                                    string profileStr = "";
                                    int profiles = rule.Profiles;
                                    if ((profiles & 1) != 0) profileStr += "Domain ";
                                    if ((profiles & 2) != 0) profileStr += "Private ";
                                    if ((profiles & 4) != 0) profileStr += "Public";
                                    profileStr = profileStr.Trim();

                                    string protocolStr = protocol;
                                    if (protocol == "6") protocolStr = "TCP";
                                    else if (protocol == "17") protocolStr = "UDP";
                                    else if (protocol == "256") protocolStr = "Any";
                                    else if (protocol == "1") protocolStr = "ICMPv4";
                                    else if (protocol == "58") protocolStr = "ICMPv6";

                                    resultList.Add(new FirewallRule
                                    {
                                        Name = name,
                                        Group = group,
                                        Profile = profileStr,
                                        Enabled = enabled,
                                        Action = action,
                                        Direction = direction,
                                        LocalPorts = localPorts,
                                        Protocol = protocolStr
                                    });
                                }
                                catch
                                {
                                    // skip
                                }
                            }
                        }
                    }
                    return resultList;
                });

                foreach (var item in list)
                {
                    Rules.Add(item);
                }
            }
            catch
            {
                // ignore
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
