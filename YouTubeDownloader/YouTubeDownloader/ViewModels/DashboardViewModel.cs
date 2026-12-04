using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YouTubeDownloader.Helpers;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.ViewModels;

public sealed partial class DashboardViewModel : PageViewModelBase
{
    private readonly IStorageRepository _storage;
    private readonly IDownloadQueueService _queueService;
    private readonly IFileManagementService _fileManagement;
    private readonly ISettingsService _settingsService;
    private readonly Action _navigateToNewDownload;

    [ObservableProperty] private int _totalVideosDownloaded;
    [ObservableProperty] private int _totalPlaylistsDownloaded;
    [ObservableProperty] private string _totalStorageUsedText = "0 B";
    [ObservableProperty] private int _activeDownloadsCount;
    [ObservableProperty] private int _completedDownloadsCount;
    [ObservableProperty] private bool _hasRecentDownloads;
    [ObservableProperty] private bool _isLoading;

    public ObservableCollection<DownloadHistoryEntry> RecentDownloads { get; } = [];

    public DashboardViewModel(
        IStorageRepository storage,
        IDownloadQueueService queueService,
        IFileManagementService fileManagement,
        ISettingsService settingsService,
        Action navigateToNewDownload)
    {
        _storage = storage;
        _queueService = queueService;
        _fileManagement = fileManagement;
        _settingsService = settingsService;
        _navigateToNewDownload = navigateToNewDownload;

        _queueService.QueueActivityChanged += (_, _) => RefreshQueueCounters();
    }

    public override async Task OnNavigatedToAsync()
    {
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsLoading = true;
        try
        {
            var history = await _storage.LoadHistoryAsync();
            var completed = history.Where(h => h.Status == DownloadStatus.Completed).ToList();

            TotalVideosDownloaded = completed.Count;
            TotalPlaylistsDownloaded = completed
                .Where(h => !string.IsNullOrWhiteSpace(h.PlaylistTitle))
                .Select(h => h.PlaylistTitle!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

            var library = _fileManagement.ScanLibrary(_settingsService.Current.DefaultDownloadDirectory, history);
            var diskBytes = library.Sum(l => l.FileSizeBytes);
            TotalStorageUsedText = FormattingHelper.FormatBytes(diskBytes > 0 ? diskBytes : completed.Sum(c => c.FileSizeBytes));

            CompletedDownloadsCount = completed.Count;
            ActiveDownloadsCount = _queueService.ActiveCount;

            RecentDownloads.Clear();
            foreach (var item in history.Take(8))
            {
                RecentDownloads.Add(item);
            }

            HasRecentDownloads = RecentDownloads.Count > 0;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void StartNewDownload() => _navigateToNewDownload();

    [RelayCommand]
    private void OpenOutputFolder(DownloadHistoryEntry? entry)
    {
        if (entry?.OutputFilePath is not null)
        {
            _fileManagement.TryOpenFolderAndSelect(entry.OutputFilePath, out _);
        }
    }

    private void RefreshQueueCounters()
    {
        ActiveDownloadsCount = _queueService.ActiveCount;
    }
}
