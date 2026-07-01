using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.DiskAnalyzer.ViewModels;

public class DiskAnalyzerViewModel : ObservableObject, IModuleMetadata
{
    public string Id => "diskanalyzer";
    public string Title => "Disk Analyzer";
    public string IconGlyph => "\uE94B";
    public string Category => "Management";
    public string Description => "Scan a drive, calculate folder sizes, and find duplicates.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 80;
    public RiskLevel Risk => RiskLevel.Low;

    private string? _selectedDrive;
    public string? SelectedDrive
    {
        get => _selectedDrive;
        set
        {
            if (SetProperty(ref _selectedDrive, value))
            {
                if (ScanCommand is AsyncRelayCommand rc)
                    rc.RaiseCanExecuteChanged();
            }
        }
    }

    public ObservableCollection<string> Drives { get; } = new();
    public ObservableCollection<FolderItem> FolderSizes { get; } = new();
    public ObservableCollection<DuplicateItem> Duplicates { get; } = new();

    private bool _isScanning;
    public bool IsScanning
    {
        get => _isScanning;
        set => SetProperty(ref _isScanning, value);
    }

    public ICommand ScanCommand { get; }

    public DiskAnalyzerViewModel()
    {
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !string.IsNullOrEmpty(SelectedDrive));
        LoadDrives();
    }

    private void LoadDrives()
    {
        try
        {
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
            {
                Drives.Add(drive.Name);
            }
            if (Drives.Any()) SelectedDrive = Drives.First();
        }
        catch { }
    }

    private async Task ScanAsync()
    {
        IsScanning = true;
        FolderSizes.Clear();
        Duplicates.Clear();

        try
        {
            await Task.Run(() =>
            {
                if (string.IsNullOrEmpty(SelectedDrive)) return;
                var root = new DirectoryInfo(SelectedDrive);
                
                // 1. Folders
                var dirs = new List<DirectoryInfo>();
                try { dirs.AddRange(root.GetDirectories()); } catch { }

                var folderSizesList = new List<FolderItem>();
                foreach (var dir in dirs)
                {
                    try
                    {
                        long size = CalculateDirectorySize(dir, 0, 2);
                        folderSizesList.Add(new FolderItem { Name = dir.Name, Path = dir.FullName, Size = size });
                    }
                    catch { }
                }

                folderSizesList = folderSizesList.OrderByDescending(x => x.Size).ToList();

                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    foreach (var item in folderSizesList) FolderSizes.Add(item);
                });

                // 2. Duplicates
                var filesByHash = new Dictionary<string, List<string>>();
                ScanForDuplicates(root, filesByHash, 0, 3); 

                var dupes = filesByHash.Where(kvp => kvp.Value.Count > 1).ToList();
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    foreach (var dupe in dupes)
                    {
                        Duplicates.Add(new DuplicateItem
                        {
                            Hash = dupe.Key,
                            Files = string.Join("\n", dupe.Value),
                            Count = dupe.Value.Count
                        });
                    }
                });
            });
        }
        catch { }
        finally
        {
            IsScanning = false;
        }
    }

    private long CalculateDirectorySize(DirectoryInfo directory, int depth, int maxDepth)
    {
        if (depth > maxDepth) return 0; 
        long size = 0;
        try
        {
            foreach (var file in directory.GetFiles())
            {
                size += file.Length;
            }
            foreach (var dir in directory.GetDirectories())
            {
                size += CalculateDirectorySize(dir, depth + 1, maxDepth);
            }
        }
        catch { }
        return size;
    }

    private void ScanForDuplicates(DirectoryInfo directory, Dictionary<string, List<string>> filesByHash, int depth, int maxDepth)
    {
        if (depth > maxDepth) return;
        try
        {
            foreach (var file in directory.GetFiles("*.*"))
            {
                // To keep it fast, we only hash files of certain size
                if (file.Length == 0 || file.Length > 1024 * 1024 * 5) continue; 
                
                var hash = ComputeHash(file.FullName);
                if (hash != null)
                {
                    if (!filesByHash.ContainsKey(hash)) filesByHash[hash] = new List<string>();
                    filesByHash[hash].Add(file.FullName);
                }
            }
            foreach (var dir in directory.GetDirectories())
            {
                ScanForDuplicates(dir, filesByHash, depth + 1, maxDepth);
            }
        }
        catch { }
    }

    private string? ComputeHash(string filePath)
    {
        try
        {
            using var md5 = MD5.Create();
            using var stream = File.OpenRead(filePath);
            var hash = md5.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
        catch
        {
            return null;
        }
    }
}

public class FolderItem
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long Size { get; set; }
    public string FormattedSize => $"{Size / (1024.0 * 1024.0):F2} MB";
}

public class DuplicateItem
{
    public string Hash { get; set; } = string.Empty;
    public string Files { get; set; } = string.Empty;
    public int Count { get; set; }
}
