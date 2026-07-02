using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.EventViewerAnalyzer.ViewModels
{
    public class EventLogItem : ObservableObject
    {
        public string LogName { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
        public string EntryType { get; set; } = string.Empty;
        public int EventId { get; set; }
        public DateTime TimeGenerated { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class EventViewerAnalyzerViewModel : ObservableObject, IModuleMetadata
    {
        private string _selectedLog = "System";
        private ObservableCollection<EventLogItem> _events = new();
        private bool _isLoading;

        public EventViewerAnalyzerViewModel()
        {
            RefreshCommand = new RelayCommand(async () => await LoadEventsAsync());
            Task.Run(LoadEventsAsync);
        }

        public string Id => "events";
        public string Title => "Event Viewer Analyzer";
        public string IconGlyph => "\uE9F4";
        public string Category => "Diagnostics";
        public string Description => "Analyze Windows Event Logs.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 30;
        public RiskLevel Risk => RiskLevel.Low;

        public ObservableCollection<string> AvailableLogs { get; } = new() { "System", "Application", "Security" };

        public string SelectedLog
        {
            get => _selectedLog;
            set
            {
                if (SetProperty(ref _selectedLog, value))
                {
                    Task.Run(LoadEventsAsync);
                }
            }
        }

        public ObservableCollection<EventLogItem> Events
        {
            get => _events;
            set => SetProperty(ref _events, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public ICommand RefreshCommand { get; }

        private async Task LoadEventsAsync()
        {
            IsLoading = true;
            try
            {
                await Task.Run(() =>
                {
                    var log = new EventLog(SelectedLog);
                    var entries = log.Entries.Cast<EventLogEntry>()
                        .OrderByDescending(e => e.TimeGenerated)
                        .Take(100)
                        .Select(e => new EventLogItem
                        {
                            LogName = SelectedLog,
                            Source = e.Source,
                            EntryType = e.EntryType.ToString(),
                            EventId = e.InstanceId > 65535 ? (int)(e.InstanceId & 0xFFFF) : (int)e.InstanceId,
                            TimeGenerated = e.TimeGenerated,
                            Message = e.Message
                        })
                        .ToList();

                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        Events.Clear();
                        foreach (var e in entries)
                        {
                            Events.Add(e);
                        }
                    });
                });
            }
            catch (Exception)
            {
                // Accessing Security log might require Admin rights
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
