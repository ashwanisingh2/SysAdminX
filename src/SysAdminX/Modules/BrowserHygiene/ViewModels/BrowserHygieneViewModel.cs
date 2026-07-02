using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.BrowserHygiene.ViewModels
{
    public class BrowserCacheInfo : ObservableObject
    {
        private bool _isSelected = true;
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        public string BrowserName { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        
        private long _sizeBytes;
        public long SizeBytes
        {
            get => _sizeBytes;
            set => SetProperty(ref _sizeBytes, value);
        }

        private string _sizeString = string.Empty;
        public string SizeString
        {
            get => _sizeString;
            set => SetProperty(ref _sizeString, value);
        }

        private string _status = "Ready";
        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }
    }

    public class BrowserHygieneViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "browser";
        public string Title => "Browser Hygiene";
        public string IconGlyph => "\uE748";
        public string Category => "Security";
        public string Description => "Manage and clean browser caches.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 150;
        public RiskLevel Risk => RiskLevel.Low;

        public ObservableCollection<BrowserCacheInfo> Caches { get; } = new ObservableCollection<BrowserCacheInfo>();

        private bool _isScanning;
        public bool IsScanning
        {
            get => _isScanning;
            set => SetProperty(ref _isScanning, value);
        }

        private bool _isCleaning;
        public bool IsCleaning
        {
            get => _isCleaning;
            set => SetProperty(ref _isCleaning, value);
        }

        public ICommand ScanCommand { get; }
        public ICommand CleanCommand { get; }

        public BrowserHygieneViewModel()
        {
            ScanCommand = new AsyncRelayCommand(ScanCachesAsync);
            CleanCommand = new AsyncRelayCommand(CleanCachesAsync);
            _ = ScanCachesAsync();
        }

        private async Task ScanCachesAsync()
        {
            if (IsScanning || IsCleaning) return;
            IsScanning = true;
            Caches.Clear();

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            
            var browserPaths = new[]
            {
                new { Name = "Google Chrome", Path = Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Cache") },
                new { Name = "Google Chrome (Code Cache)", Path = Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Code Cache") },
                new { Name = "Microsoft Edge", Path = Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Cache") },
                new { Name = "Microsoft Edge (Code Cache)", Path = Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Code Cache") },
                new { Name = "Mozilla Firefox", Path = Path.Combine(localAppData, @"Mozilla\Firefox\Profiles") }
            };

            foreach (var bp in browserPaths)
            {
                if (bp.Name == "Mozilla Firefox")
                {
                    if (Directory.Exists(bp.Path))
                    {
                        var profiles = Directory.GetDirectories(bp.Path);
                        foreach (var profile in profiles)
                        {
                            var cachePath = Path.Combine(profile, "cache2");
                            await AddCacheInfoAsync("Firefox", cachePath);
                        }
                    }
                }
                else
                {
                    await AddCacheInfoAsync(bp.Name, bp.Path);
                }
            }

            IsScanning = false;
        }

        private async Task AddCacheInfoAsync(string name, string path)
        {
            if (!Directory.Exists(path)) return;

            long size = await Task.Run(() => GetDirectorySize(path));
            
            var info = new BrowserCacheInfo
            {
                BrowserName = name,
                Path = path,
                SizeBytes = size,
                SizeString = FormatSize(size)
            };
            Caches.Add(info);
        }

        private long GetDirectorySize(string folderPath)
        {
            if (!Directory.Exists(folderPath)) return 0;
            try
            {
                return new DirectoryInfo(folderPath).EnumerateFiles("*", SearchOption.AllDirectories).Sum(fi => fi.Length);
            }
            catch
            {
                return 0;
            }
        }

        private string FormatSize(long bytes)
        {
            if (bytes == 0) return "0 B";
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int counter = 0;
            decimal number = bytes;
            while (Math.Round(number / 1024) >= 1 && counter < suffixes.Length - 1)
            {
                number = number / 1024;
                counter++;
            }
            return string.Format("{0:n1} {1}", number, suffixes[counter]);
        }

        private async Task CleanCachesAsync()
        {
            if (IsScanning || IsCleaning) return;
            IsCleaning = true;

            var itemsToClean = Caches.Where(c => c.IsSelected).ToList();
            
            foreach (var cache in itemsToClean)
            {
                cache.Status = "Cleaning...";
                await Task.Run(() => 
                {
                    try
                    {
                        if (Directory.Exists(cache.Path))
                        {
                            var dir = new DirectoryInfo(cache.Path);
                            foreach (var file in dir.GetFiles()) { try { file.Delete(); } catch { } }
                            foreach (var subDir in dir.GetDirectories()) { try { subDir.Delete(true); } catch { } }
                        }
                        cache.SizeBytes = GetDirectorySize(cache.Path);
                        cache.Status = "Cleaned";
                    }
                    catch
                    {
                        cache.Status = "Error";
                    }
                });
                
                cache.SizeString = FormatSize(cache.SizeBytes);
            }

            IsCleaning = false;
        }
    }
}
