using Microsoft.Win32;
using SysAdminX.Core;
using System;
using System.Collections.ObjectModel;

namespace SysAdminX.Modules.RegistryTools.ViewModels
{
    public class RegistryKeyNode : ObservableObject
    {
        public RegistryKeyNode(RegistryKey? key, string name)
        {
            Key = key;
            Name = name;
            Children = new ObservableCollection<RegistryKeyNode>();
            
            try 
            {
                if (key != null && key.SubKeyCount > 0)
                {
                    Children.Add(new RegistryKeyNode(null, "Loading..."));
                }
            } 
            catch { }
        }

        public string Name { get; }
        public RegistryKey? Key { get; }
        public ObservableCollection<RegistryKeyNode> Children { get; }

        private bool _isExpanded;
        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (SetProperty(ref _isExpanded, value) && value && Children.Count == 1 && Children[0].Key == null)
                {
                    LoadChildren();
                }
            }
        }

        private void LoadChildren()
        {
            Children.Clear();
            if (Key == null) return;

            try
            {
                foreach (var subKeyName in Key.GetSubKeyNames())
                {
                    try
                    {
                        var subKey = Key.OpenSubKey(subKeyName);
                        Children.Add(new RegistryKeyNode(subKey, subKeyName));
                    }
                    catch (System.Security.SecurityException)
                    {
                        Children.Add(new RegistryKeyNode(null, subKeyName + " (Access Denied)"));
                    }
                    catch
                    {
                        Children.Add(new RegistryKeyNode(null, subKeyName));
                    }
                }
            }
            catch { }
        }
    }

    public class RegistryValueItem
    {
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Data { get; set; } = string.Empty;
    }

    public class RegistryToolsViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "registry";
        public string Title => "Registry Editor";
        public string IconGlyph => "\uE823";
        public string Category => "Tools";
        public string Description => "Browse and view registry keys and values.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 90;
        public RiskLevel Risk => RiskLevel.High;

        public ObservableCollection<RegistryKeyNode> RootKeys { get; } = new ObservableCollection<RegistryKeyNode>();
        public ObservableCollection<RegistryValueItem> SelectedValues { get; } = new ObservableCollection<RegistryValueItem>();

        private RegistryKeyNode? _selectedNode;
        public RegistryKeyNode? SelectedNode
        {
            get => _selectedNode;
            set
            {
                if (SetProperty(ref _selectedNode, value))
                {
                    LoadValues();
                }
            }
        }

        public RegistryToolsViewModel()
        {
            try
            {
                RootKeys.Add(new RegistryKeyNode(Registry.LocalMachine, "HKEY_LOCAL_MACHINE"));
                RootKeys.Add(new RegistryKeyNode(Registry.CurrentUser, "HKEY_CURRENT_USER"));
            }
            catch { }
        }

        public void LoadValues()
        {
            SelectedValues.Clear();
            if (SelectedNode?.Key == null) return;

            try
            {
                foreach (var valueName in SelectedNode.Key.GetValueNames())
                {
                    try
                    {
                        var name = string.IsNullOrEmpty(valueName) ? "(Default)" : valueName;
                        var kind = SelectedNode.Key.GetValueKind(valueName);
                        var val = SelectedNode.Key.GetValue(valueName);
                        
                        SelectedValues.Add(new RegistryValueItem
                        {
                            Name = name,
                            Type = kind.ToString(),
                            Data = val?.ToString() ?? string.Empty
                        });
                    }
                    catch { }
                }
            }
            catch { }
        }
    }
}
