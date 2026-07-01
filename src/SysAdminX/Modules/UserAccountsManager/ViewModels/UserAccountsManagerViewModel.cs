using System;
using System.Collections.ObjectModel;
using System.DirectoryServices.AccountManagement;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.UserAccountsManager.ViewModels
{
    public class PrincipalItem : ObservableObject
    {
        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        private string _description = string.Empty;
        public string Description
        {
            get => _description;
            set => SetProperty(ref _description, value);
        }

        private bool _isGroup;
        public bool IsGroup
        {
            get => _isGroup;
            set 
            {
                if (SetProperty(ref _isGroup, value))
                {
                    OnPropertyChanged(nameof(TypeName));
                    OnPropertyChanged(nameof(CanToggleStatus));
                }
            }
        }

        private bool _isEnabled;
        public bool IsEnabled
        {
            get => _isEnabled;
            set 
            {
                if (SetProperty(ref _isEnabled, value))
                {
                    OnPropertyChanged(nameof(ActionName));
                }
            }
        }

        public string TypeName => IsGroup ? "Group" : "User";
        public string ActionName => IsEnabled ? "Disable" : "Enable";

        public bool CanToggleStatus => !IsGroup;
    }

    public class UserAccountsManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "users";
        public string Title => "User Accounts";
        public string IconGlyph => "\uE716";
        public string Category => "Management";
        public string Description => "Manage local users and groups.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 50;
        public RiskLevel Risk => RiskLevel.High;

        public ObservableCollection<PrincipalItem> Principals { get; } = new ObservableCollection<PrincipalItem>();

        public ICommand LoadPrincipalsCommand { get; }
        public ICommand ToggleStatusCommand { get; }

        public UserAccountsManagerViewModel()
        {
            LoadPrincipalsCommand = new RelayCommand(LoadPrincipals);
            ToggleStatusCommand = new RelayCommand(ToggleStatus);
            LoadPrincipals();
        }

        private void LoadPrincipals()
        {
            Principals.Clear();
            try
            {
                using var context = new PrincipalContext(ContextType.Machine);
                
                // Load Users
                using var userPrincipal = new UserPrincipal(context);
                using var userSearcher = new PrincipalSearcher(userPrincipal);
                foreach (UserPrincipal user in userSearcher.FindAll())
                {
                    Principals.Add(new PrincipalItem
                    {
                        Name = user.Name ?? string.Empty,
                        Description = user.Description ?? string.Empty,
                        IsGroup = false,
                        IsEnabled = user.Enabled ?? false
                    });
                }

                // Load Groups
                using var groupPrincipal = new GroupPrincipal(context);
                using var groupSearcher = new PrincipalSearcher(groupPrincipal);
                foreach (GroupPrincipal group in groupSearcher.FindAll())
                {
                    Principals.Add(new PrincipalItem
                    {
                        Name = group.Name ?? string.Empty,
                        Description = group.Description ?? string.Empty,
                        IsGroup = true,
                        IsEnabled = true
                    });
                }
            }
            catch (Exception)
            {
                // Handle exception or log
            }
        }

        private void ToggleStatus(object? parameter)
        {
            if (parameter is not PrincipalItem item || item.IsGroup) return;

            try
            {
                using var context = new PrincipalContext(ContextType.Machine);
                using var user = UserPrincipal.FindByIdentity(context, item.Name);
                if (user != null)
                {
                    user.Enabled = !user.Enabled;
                    user.Save();
                    item.IsEnabled = user.Enabled ?? false;
                }
            }
            catch (Exception)
            {
                // Handle exception or log
            }
        }
    }
}
