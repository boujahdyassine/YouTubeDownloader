using System.Collections.ObjectModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.ViewModels;

public sealed partial class DownloadHistoryViewModel : PageViewModelBase
{
    private readonly IStorageRepository _storage;
    private readonly IDownloadQueueService _queueService;
    private readonly IFileManagementService _fileManagement;
    private readonly IDialogService _dialogService;
    private List<DownloadHistoryEntry> _allEntries = [];

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private string _selectedStatusFilter = "All";
    [ObservableProperty] private string _selectedSortOrder = "Newest";
    [ObservableProperty] private bool _isEmpty = true;

    public ObservableCollection<DownloadHistoryEntry> FilteredEntries { get; } = [];
    public IReadOnlyList<string> StatusFilterOptions { get; } = ["All", "Completed", "Failed", "Cancelled"];
    public IReadOnlyList<string> SortOptions { get; } = ["Newest", "Oldest", "Title", "Size"];

    public DownloadHistoryViewModel(
        IStorageRepository storage,
        IDownloadQueueService queueService,
        IFileManagementService fileManagement,
        IDialogService dialogService)
    {
        _storage = storage;
        _queueService = queueService;
        _fileManagement = fileManagement;
        _dialogService = dialogService;
    }

    public override async Task OnNavigatedToAsync()
    {
        await LoadAsync();
    }

    partial void OnSearchQueryChanged(string value) => ApplyFilters();
    partial void OnSelectedStatusFilterChanged(string value) => ApplyFilters();
    partial void OnSelectedSortOrderChanged(string value) => ApplyFilters();

    [RelayCommand]
    private async Task LoadAsync()
    {
        _allEntries = (await _storage.LoadHistoryAsync()).ToList();
        ApplyFilters();
    }

    [RelayCommand]
    private void OpenFile(DownloadHistoryEntry? entry)
    {
        if (entry?.OutputFilePath is null)
        {
            return;
        }

        if (!_fileManagement.TryOpenFile(entry.OutputFilePath, out var err))
        {
            _dialogService.ShowError("Open File", err ?? "Unable to open file.");
        }
    }

    [RelayCommand]
    private void OpenFolder(DownloadHistoryEntry? entry)
    {
        if (entry?.OutputFilePath is null)
        {
            return;
        }

        if (!_fileManagement.TryOpenFolderAndSelect(entry.OutputFilePath, out var err))
        {
            _dialogService.ShowError("Open Folder", err ?? "Unable to open folder.");
        }
    }

    [RelayCommand]
    private async Task RetryAsync(DownloadHistoryEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        var options = string.IsNullOrWhiteSpace(entry.SerializedOptionsJson)
            ? new DownloadOptions()
            : JsonSerializer.Deserialize<DownloadOptions>(entry.SerializedOptionsJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))
              ?? new DownloadOptions();

        var task = new DownloadTaskItem
        {
            VideoId = entry.VideoId,
            SourceUrl = entry.SourceUrl,
            Title = entry.Title,
            ChannelName = entry.ChannelName,
            ThumbnailUrl = entry.ThumbnailUrl,
            Duration = entry.Duration,
            Options = options
        };

        await _queueService.EnqueueAsync(task);
    }

    [RelayCommand]
    private async Task DeleteEntryAsync(DownloadHistoryEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        await _storage.DeleteHistoryEntryAsync(entry.Id);
        _allEntries.RemoveAll(e => e.Id == entry.Id);
        ApplyFilters();
    }

    [RelayCommand]
    private async Task ClearAllAsync()
    {
        if (_allEntries.Count == 0)
        {
            return;
        }

        if (!_dialogService.Confirm("Clear History", "Remove all entries from download history? Downloaded files on disk will not be deleted."))
        {
            return;
        }

        await _storage.ClearHistoryAsync();
        _allEntries.Clear();
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        IEnumerable<DownloadHistoryEntry> query = _allEntries;

        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            var term = SearchQuery.Trim();
            query = query.Where(e =>
                e.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.ChannelName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.Format.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        query = SelectedStatusFilter switch
        {
            "Completed" => query.Where(e => e.Status == DownloadStatus.Completed),
            "Failed" => query.Where(e => e.Status == DownloadStatus.Failed),
            "Cancelled" => query.Where(e => e.Status == DownloadStatus.Cancelled),
            _ => query
        };

        query = SelectedSortOrder switch
        {
            "Oldest" => query.OrderBy(e => e.Timestamp),
            "Title" => query.OrderBy(e => e.Title, StringComparer.OrdinalIgnoreCase),
            "Size" => query.OrderByDescending(e => e.FileSizeBytes),
            _ => query.OrderByDescending(e => e.Timestamp)
        };

        FilteredEntries.Clear();
        foreach (var item in query)
        {
            FilteredEntries.Add(item);
        }

        IsEmpty = FilteredEntries.Count == 0;
    }
}
