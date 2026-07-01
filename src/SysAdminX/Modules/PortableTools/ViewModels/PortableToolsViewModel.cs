using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.PortableTools.ViewModels;

public sealed class PortableToolsViewModel : ObservableObject, IModuleMetadata
{
    private readonly PortableToolsService _service;
    private readonly RollingFileLogger _logger;
    private string _statusMessage = "Double-click or select a tool and launch it.";

    public PortableToolsViewModel(PortableToolsService service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        Tools = new ObservableCollection<PortableTool>(_service.GetTools());
        LaunchCommand = new RelayCommand(param => Launch(param as PortableTool));
    }

    public ObservableCollection<PortableTool> Tools { get; }
    public RelayCommand LaunchCommand { get; }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    private void Launch(PortableTool? tool)
    {
        if (tool is null) return;
        StatusMessage = _service.Launch(tool)
            ? $"Launched {tool.Name}."
            : $"Could not launch {tool.Name}. It may require elevation or a different Windows edition.";
    }

    public string Id => "PortableTools";
    public string Title => "PortableTools";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "PortableTools module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
