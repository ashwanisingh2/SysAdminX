using SysAdminX.Core;

namespace SysAdminX.Modules.UsbControl.ViewModels
{
    public class UsbControlViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "usb";
        public string Title => "UsbControl";
        public string IconGlyph => "\uE978";
        public string Category => "Security";
        public string Description => "Manage UsbControl.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 140;
        public RiskLevel Risk => RiskLevel.Medium;
    }
}
