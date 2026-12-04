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

    public ObservableCollection<DownloadTaskItem> Tasks => _queueService.Tasks;

    [ObservableProperty] private bool _isQueueEmpty = true;

    public DownloadQueueViewModel(IDownloadQueueService queueService, IFileManagementService fileManagement)
    {
        _queueService = queueService;
        _fileManagement = fileManagement;
        _queueService.Tasks.CollectionChanged += (_, _) => IsQueueEmpty = _queueService.Tasks.Count == 0;
        IsQueueEmpty = _queueService.Tasks.Count == 0;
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
