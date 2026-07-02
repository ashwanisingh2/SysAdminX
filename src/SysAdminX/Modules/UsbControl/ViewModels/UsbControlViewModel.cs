using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Management;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Win32;
using SysAdminX.Core;

namespace SysAdminX.Modules.UsbControl.ViewModels
{
    public class UsbDevice : ObservableObject
    {
        public string Name { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class UsbControlViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "usb";
        public string Title => "UsbControl";
        public string IconGlyph => "\uE978";
        public string Category => "Security";
        public string Description => "Manage USB Devices & Storage.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 140;
        public RiskLevel Risk => RiskLevel.Medium;

        public ObservableCollection<UsbDevice> Devices { get; } = new ObservableCollection<UsbDevice>();

        private bool _isUsbStorageEnabled;
        public bool IsUsbStorageEnabled
        {
            get => _isUsbStorageEnabled;
            set
            {
                if (SetProperty(ref _isUsbStorageEnabled, value))
                {
                    ApplyUsbStoragePolicy(value);
                }
            }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public ICommand RefreshCommand { get; }

        public UsbControlViewModel()
        {
            RefreshCommand = new AsyncRelayCommand(LoadDevicesAsync);
            CheckUsbStoragePolicy();
            _ = LoadDevicesAsync();
        }

        private void CheckUsbStoragePolicy()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\USBSTOR");
                if (key != null)
                {
                    object? val = key.GetValue("Start");
                    if (val is int startValue)
                    {
                        // 3 means manual (enabled), 4 means disabled
                        _isUsbStorageEnabled = (startValue == 3);
                        OnPropertyChanged(nameof(IsUsbStorageEnabled));
                    }
                }
            }
            catch { }
        }

        private void ApplyUsbStoragePolicy(bool enable)
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\USBSTOR", true);
                if (key != null)
                {
                    key.SetValue("Start", enable ? 3 : 4, RegistryValueKind.DWord);
                }
            }
            catch { }
        }

        private async Task LoadDevicesAsync()
        {
            IsLoading = true;
            Devices.Clear();

            try
            {
                var list = await Task.Run(() =>
                {
                    var result = new List<UsbDevice>();
                    using var searcher = new ManagementObjectSearcher("Select * From Win32_PnPEntity Where DeviceID Like 'USB%'");
                    foreach (var device in searcher.Get())
                    {
                        string name = device["Name"]?.ToString() ?? "Unknown";
                        string deviceId = device["DeviceID"]?.ToString() ?? "";
                        string status = device["Status"]?.ToString() ?? "";
                        string description = device["Description"]?.ToString() ?? "";

                        result.Add(new UsbDevice
                        {
                            Name = name,
                            DeviceId = deviceId,
                            Status = status,
                            Description = description
                        });
                    }
                    return result;
                });

                foreach (var item in list)
                {
                    Devices.Add(item);
                }
            }
            catch { }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
