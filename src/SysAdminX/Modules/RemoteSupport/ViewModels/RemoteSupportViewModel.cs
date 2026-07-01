using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.RemoteSupport.ViewModels;

public sealed class RemoteSupportViewModel : ObservableObject, IModuleMetadata
{
    private readonly RemoteSupportService _service;
    private readonly RollingFileLogger _logger;

    private RemoteTool? _selectedTool;
    private string _targetComputer = string.Empty;
    private string _statusMessage = "Select a built-in remote tool and launch it. No third-party agents are used.";

    public RemoteSupportViewModel(RemoteSupportService service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        Tools = new ObservableCollection<RemoteTool>(_service.GetTools());
        LaunchCommand = new RelayCommand(Launch, () => SelectedTool is not null);
    }

    public ObservableCollection<RemoteTool> Tools { get; }
    public RelayCommand LaunchCommand { get; }

    public RemoteTool? SelectedTool
    {
        get => _selectedTool;
        set
        {
            if (SetProperty(ref _selectedTool, value))
            {
                LaunchCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(TargetHintVisible));
            }
        }
    }

    public string TargetComputer { get => _targetComputer; set => SetProperty(ref _targetComputer, value); }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public bool TargetHintVisible => SelectedTool?.AcceptsTarget ?? false;

    private void Launch()
    {
        if (SelectedTool is null) return;
        var ok = _service.Launch(SelectedTool, TargetComputer);
        StatusMessage = ok
            ? $"Launched {SelectedTool.Name}."
            : $"Could not launch {SelectedTool.Name}. It may not be available on this Windows edition.";
    }

    public string Id => "RemoteSupport";
    public string Title => "RemoteSupport";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "RemoteSupport module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
