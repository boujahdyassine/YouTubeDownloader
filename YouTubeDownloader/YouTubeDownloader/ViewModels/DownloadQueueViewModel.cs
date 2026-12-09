using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.ViewModels;

public sealed partial class DownloadQueueViewModel : PageViewModelBase
{
    private readonly IDownloadQueueService _queueService;
    private readonly IFileManagementService _fileManagement;
    private readonly IDialogService _dialogService;

    public ObservableCollection<DownloadTaskItem> Tasks => _queueService.Tasks;

    [ObservableProperty] private bool _isQueueEmpty = true;
    [ObservableProperty] private bool _hasFailedTasks;

    public DownloadQueueViewModel(
        IDownloadQueueService queueService,
        IFileManagementService fileManagement,
        IDialogService dialogService)
    {
        _queueService = queueService;
        _fileManagement = fileManagement;
        _dialogService = dialogService;
        _queueService.Tasks.CollectionChanged += (_, _) => RefreshQueueFlags();
        _queueService.QueueActivityChanged += (_, _) => RefreshQueueFlags();
        RefreshQueueFlags();
    }

    private void RefreshQueueFlags()
    {
        IsQueueEmpty = _queueService.Tasks.Count == 0;
        HasFailedTasks = _queueService.Tasks.Any(t => t.Status == DownloadStatus.Failed);
    }

    [RelayCommand]
    private void Pause(DownloadTaskItem? task)
    {
        if (task is not null)
        {
            _queueService.Pause(task.Id);
        }
    }

    [RelayCommand]
    private void Resume(DownloadTaskItem? task)
    {
        if (task is not null)
        {
            _queueService.Resume(task.Id);
        }
    }

    [RelayCommand]
    private void Cancel(DownloadTaskItem? task)
    {
        if (task is not null)
        {
            _queueService.Cancel(task.Id);
        }
    }

    [RelayCommand]
    private async Task RetryAsync(DownloadTaskItem? task)
    {
        if (task is not null)
        {
            await _queueService.RetryAsync(task.Id);
        }
    }

    [RelayCommand]
    private async Task RetryAllFailedAsync()
    {
        await _queueService.RetryAllFailedAsync();
    }

    [RelayCommand]
    private void CopyErrorReport()
    {
        var report = _queueService.BuildErrorReport();
        _dialogService.CopyToClipboard(report);
        _dialogService.ShowInfo("Error Report", "Failed task error report copied to clipboard.");
    }

    [RelayCommand]
    private void SaveErrorReport()
    {
        var report = _queueService.BuildErrorReport();
        _dialogService.SaveTextFile("Save Error Report", $"YouDM_Errors_{DateTime.Now:yyyyMMdd_HHmm}.txt", report);
    }

    [RelayCommand]
    private async Task RemoveAsync(DownloadTaskItem? task)
    {
        if (task is not null)
        {
            await _queueService.RemoveAsync(task.Id);
        }
    }

    [RelayCommand]
    private void OpenOutputFolder(DownloadTaskItem? task)
    {
        if (task?.OutputFilePath is not null)
        {
            _fileManagement.TryOpenFolderAndSelect(task.OutputFilePath, out _);
        }
    }

    [RelayCommand]
    private async Task ClearCompletedAsync()
    {
        await _queueService.ClearCompletedAsync();
    }
}
