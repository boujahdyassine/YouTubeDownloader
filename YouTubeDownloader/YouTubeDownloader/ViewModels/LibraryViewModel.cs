using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.ViewModels;

public sealed partial class LibraryViewModel : PageViewModelBase
{
    private readonly IFileManagementService _fileManagement;
    private readonly IStorageRepository _storage;
    private readonly ISettingsService _settingsService;
    private readonly IDialogService _dialogService;
    private List<LibraryItem> _allItems = [];

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private LibraryCategory _selectedCategory = LibraryCategory.All;
    [ObservableProperty] private string _selectedSort = "Date";
    [ObservableProperty] private bool _isGridView = true;
    [ObservableProperty] private bool _isEmpty = true;

    public ObservableCollection<LibraryItem> Items { get; } = [];
    public IReadOnlyList<LibraryCategory> Categories { get; } =
        [LibraryCategory.All, LibraryCategory.Videos, LibraryCategory.Audio, LibraryCategory.Playlists];
    public IReadOnlyList<string> SortOptions { get; } = ["Date", "Name", "Size", "Format"];

    public LibraryViewModel(
        IFileManagementService fileManagement,
        IStorageRepository storage,
        ISettingsService settingsService,
        IDialogService dialogService)
    {
        _fileManagement = fileManagement;
        _storage = storage;
        _settingsService = settingsService;
        _dialogService = dialogService;
    }

    public override async Task OnNavigatedToAsync()
    {
        await RefreshAsync();
    }

    partial void OnSearchQueryChanged(string value) => ApplyFilters();
    partial void OnSelectedCategoryChanged(LibraryCategory value) => ApplyFilters();
    partial void OnSelectedSortChanged(string value) => ApplyFilters();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        var history = await _storage.LoadHistoryAsync();
        _allItems = _fileManagement
            .ScanLibrary(_settingsService.Current.DefaultDownloadDirectory, history)
            .ToList();
        ApplyFilters();
    }

    [RelayCommand]
    private void ToggleViewMode() => IsGridView = !IsGridView;

    [RelayCommand]
    private void OpenFile(LibraryItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (!_fileManagement.TryOpenFile(item.FilePath, out var err))
        {
            _dialogService.ShowError("Open File", err ?? "Unable to open file.");
        }
    }

    [RelayCommand]
    private void OpenFolder(LibraryItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (!_fileManagement.TryOpenFolderAndSelect(item.FilePath, out var err))
        {
            _dialogService.ShowError("Open Folder", err ?? "Unable to open folder.");
        }
    }

    [RelayCommand]
    private void DeleteFile(LibraryItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (_settingsService.Current.ConfirmBeforeDelete)
        {
            var confirmed = _dialogService.Confirm(
                "Delete Media File",
                $"Permanently delete \"{item.FileName}\" from disk?");
            if (!confirmed)
            {
                return;
            }
        }

        if (_fileManagement.TryDeleteFile(item.FilePath, out var err))
        {
            _allItems.Remove(item);
            ApplyFilters();
        }
        else
        {
            _dialogService.ShowError("Delete File", err ?? "Could not delete file.");
        }
    }

    private void ApplyFilters()
    {
        IEnumerable<LibraryItem> query = _allItems;

        if (SelectedCategory != LibraryCategory.All)
        {
            query = query.Where(i => i.Category == SelectedCategory);
        }

        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            var term = SearchQuery.Trim();
            query = query.Where(i =>
                i.FileName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                i.ChannelName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        query = SelectedSort switch
        {
            "Name" => query.OrderBy(i => i.Title, StringComparer.OrdinalIgnoreCase),
            "Size" => query.OrderByDescending(i => i.FileSizeBytes),
            "Format" => query.OrderBy(i => i.Format, StringComparer.OrdinalIgnoreCase),
            _ => query.OrderByDescending(i => i.DownloadedAt)
        };

        Items.Clear();
        foreach (var item in query)
        {
            Items.Add(item);
        }

        IsEmpty = Items.Count == 0;
    }
}
