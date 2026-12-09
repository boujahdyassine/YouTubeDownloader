using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using Microsoft.Extensions.Logging;
using YouTubeDownloader.Models;

namespace YouTubeDownloader.Services;

public sealed class DownloadQueueService : IDownloadQueueService
{
    private readonly IDownloadEngine _downloadEngine;
    private readonly IStorageRepository _storage;
    private readonly ISettingsService _settingsService;
    private readonly INotificationService _notificationService;
    private readonly IFileManagementService? _fileManagement;
    private readonly ILogger<DownloadQueueService> _logger;

    private sealed class ActiveTaskRun
    {
        public CancellationTokenSource Cts { get; } = new();
        public volatile bool IsPaused;
        public volatile bool IsCancelled;
        public volatile bool IsFinished;
    }

    private readonly ConcurrentDictionary<Guid, ActiveTaskRun> _activeRuns = new();
    private readonly object _tasksLock = new();
    private readonly SemaphoreSlim _schedulerLock = new(1, 1);
    private int _maxConcurrent;
    private int _activeWorkers;
    private string? _lastBatchOutputFolder;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public ObservableCollection<DownloadTaskItem> Tasks { get; } = [];

    public int ActiveCount
    {
        get
        {
            lock (_tasksLock)
            {
                return Tasks.Count(t =>
                    t.Status is DownloadStatus.FetchingStreams or DownloadStatus.Downloading or DownloadStatus.Converting or DownloadStatus.Tagging);
            }
        }
    }

    public double TotalBytesPerSecond
    {
        get
        {
            lock (_tasksLock)
            {
                return Tasks
                    .Where(t => t.Status == DownloadStatus.Downloading)
                    .Sum(t => t.BytesPerSecond);
            }
        }
    }

    public event EventHandler? QueueActivityChanged;

    public DownloadQueueService(
        IDownloadEngine downloadEngine,
        IStorageRepository storage,
        ISettingsService settingsService,
        INotificationService notificationService,
        ILogger<DownloadQueueService> logger,
        IFileManagementService? fileManagement = null)
    {
        _downloadEngine = downloadEngine;
        _storage = storage;
        _settingsService = settingsService;
        _notificationService = notificationService;
        _logger = logger;
        _fileManagement = fileManagement;
        _maxConcurrent = Math.Clamp(settingsService.Current.MaxSimultaneousDownloads, 1, 8);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _storage.InitializeAsync(cancellationToken);
        var persisted = await _storage.LoadPersistedQueueAsync(cancellationToken);

        RunOnUiThread(() =>
        {
            lock (_tasksLock)
            {
                Tasks.Clear();
                foreach (var item in persisted)
                {
                    Tasks.Add(item);
                }
            }
        });

        _maxConcurrent = Math.Clamp(_settingsService.Current.MaxSimultaneousDownloads, 1, 8);
        ScheduleWorkers();
    }

    public async Task EnqueueAsync(DownloadTaskItem task, CancellationToken cancellationToken = default)
    {
        await EnqueueRangeAsync([task], cancellationToken);
    }

    public async Task EnqueueRangeAsync(IEnumerable<DownloadTaskItem> tasks, CancellationToken cancellationToken = default)
    {
        var added = new List<DownloadTaskItem>();
        foreach (var item in tasks)
        {
            bool isDuplicate;
            lock (_tasksLock)
            {
                // Avoid duplicate active/queued download tasks for same video, mode, and quality
                isDuplicate = Tasks.Any(existing =>
                    existing.VideoId.Equals(item.VideoId, StringComparison.OrdinalIgnoreCase) &&
                    existing.Options.Mode == item.Options.Mode &&
                    existing.Options.FormatDisplay == item.Options.FormatDisplay &&
                    existing.Options.QualityDisplay == item.Options.QualityDisplay &&
                    existing.Status is DownloadStatus.Queued or DownloadStatus.FetchingStreams or DownloadStatus.Downloading or DownloadStatus.Converting or DownloadStatus.Paused);
            }

            var dedupActiveQueue = item.Options.AvoidDuplicates &&
                                   item.Options.DuplicateHandling != DuplicateHandlingMode.Overwrite;

            if (isDuplicate && dedupActiveQueue)
            {
                _logger.LogInformation("Skipped duplicate queued task for video {VideoId}", item.VideoId);
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Options.OutputDirectory))
            {
                item.Options.OutputDirectory = _settingsService.Current.DefaultDownloadDirectory;
            }

            _lastBatchOutputFolder = item.Options.OutputDirectory;
            await _storage.SaveQueueItemAsync(item, cancellationToken);
            added.Add(item);
        }

        if (added.Count > 0)
        {
            RunOnUiThread(() =>
            {
                lock (_tasksLock)
                {
                    foreach (var item in added)
                    {
                        Tasks.Add(item);
                    }
                }
            });

            RaiseActivityChanged();
            ScheduleWorkers();
        }
    }

    public void Pause(Guid taskId)
    {
        var task = FindTask(taskId);
        if (task is null || !task.CanPause)
        {
            return;
        }

        if (_activeRuns.TryGetValue(taskId, out var run))
        {
            run.IsPaused = true;
            run.Cts.Cancel();
        }

        RunOnUiThread(() =>
        {
            task.Status = DownloadStatus.Paused;
            task.BytesPerSecond = 0;
            task.EstimatedRemaining = null;
            task.StatusDetail = "Paused";
        });

        _ = PersistSafeAsync(task);
        RaiseActivityChanged();
    }

    public void Resume(Guid taskId)
    {
        var task = FindTask(taskId);
        if (task is null || !task.CanResume)
        {
            return;
        }

        RunOnUiThread(() =>
        {
            task.Status = DownloadStatus.Queued;
            task.StatusDetail = "Queued to resume";
            task.ErrorMessage = null;
        });

        _ = PersistSafeAsync(task);
        RaiseActivityChanged();
        ScheduleWorkers();
    }

    public void Cancel(Guid taskId)
    {
        var task = FindTask(taskId);
        if (task is null || !task.CanCancel)
        {
            return;
        }

        if (_activeRuns.TryGetValue(taskId, out var run))
        {
            run.IsCancelled = true;
            run.Cts.Cancel();
        }

        RunOnUiThread(() =>
        {
            task.Status = DownloadStatus.Cancelled;
            task.BytesPerSecond = 0;
            task.EstimatedRemaining = null;
            task.StatusDetail = "Cancelled";
            task.CompletedAt = DateTimeOffset.UtcNow;
        });

        _ = RecordHistorySafeAsync(task);
        _ = PersistSafeAsync(task);
        RaiseActivityChanged();
    }

    public async Task RetryAsync(Guid taskId)
    {
        var task = FindTask(taskId);
        if (task is null)
        {
            return;
        }

        RunOnUiThread(() =>
        {
            task.Status = DownloadStatus.Queued;
            task.ErrorMessage = null;
            task.ErrorCategory = null;
            task.ProgressPercentage = 0;
            task.DownloadedBytes = 0;
            task.BytesPerSecond = 0;
            task.EstimatedRemaining = null;
            task.StatusDetail = "Queued for retry";
        });

        await _storage.SaveQueueItemAsync(task);
        RaiseActivityChanged();
        ScheduleWorkers();
    }

    public async Task RetryAllFailedAsync()
    {
        List<DownloadTaskItem> failedTasks;
        lock (_tasksLock)
        {
            failedTasks = Tasks.Where(t => t.Status == DownloadStatus.Failed).ToList();
        }

        if (failedTasks.Count == 0)
        {
            return;
        }

        foreach (var task in failedTasks)
        {
            RunOnUiThread(() =>
            {
                task.Status = DownloadStatus.Queued;
                task.ErrorMessage = null;
                task.ErrorCategory = null;
                task.ProgressPercentage = 0;
                task.DownloadedBytes = 0;
                task.BytesPerSecond = 0;
                task.EstimatedRemaining = null;
                task.StatusDetail = "Queued for retry";
            });

            await _storage.SaveQueueItemAsync(task);
        }

        RaiseActivityChanged();
        ScheduleWorkers();
    }

    public string BuildErrorReport()
    {
        List<DownloadTaskItem> failedTasks;
        lock (_tasksLock)
        {
            failedTasks = Tasks.Where(t => t.Status == DownloadStatus.Failed).ToList();
        }

        var sb = new StringBuilder();
        sb.AppendLine($"YouDM YouTube Downloader - Error Report ({DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss})");
        sb.AppendLine(new string('-', 72));

        if (failedTasks.Count == 0)
        {
            sb.AppendLine("No failed tasks in the current queue.");
            return sb.ToString();
        }

        foreach (var item in failedTasks)
        {
            sb.AppendLine($"Title:    {item.Title}");
            sb.AppendLine($"URL:      {item.SourceUrl}");
            sb.AppendLine($"Format:   {item.FormatLabel} ({item.QualityLabel})");
            sb.AppendLine($"Category: {item.ErrorCategory?.ToString() ?? "Unknown"}");
            sb.AppendLine($"Error:    {item.ErrorMessage}");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    public async Task RemoveAsync(Guid taskId)
    {
        var task = FindTask(taskId);
        if (task is null)
        {
            return;
        }

        if (_activeRuns.TryGetValue(taskId, out var run))
        {
            run.IsCancelled = true;
            run.Cts.Cancel();
        }

        RunOnUiThread(() =>
        {
            lock (_tasksLock)
            {
                Tasks.Remove(task);
            }
        });
        await _storage.DeleteQueueItemAsync(taskId);
        RaiseActivityChanged();
    }

    public async Task ClearCompletedAsync()
    {
        List<DownloadTaskItem> toRemove;
        lock (_tasksLock)
        {
            toRemove = Tasks.Where(t => t.Status is DownloadStatus.Completed or DownloadStatus.Cancelled).ToList();
        }

        foreach (var item in toRemove)
        {
            RunOnUiThread(() =>
            {
                lock (_tasksLock)
                {
                    Tasks.Remove(item);
                }
            });
            await _storage.DeleteQueueItemAsync(item.Id);
        }

        RaiseActivityChanged();
    }

    public void ApplyConcurrencyLimit(int maxSimultaneousDownloads)
    {
        _maxConcurrent = Math.Clamp(maxSimultaneousDownloads, 1, 8);
        ScheduleWorkers();
    }

    private DownloadTaskItem? FindTask(Guid taskId)
    {
        lock (_tasksLock)
        {
            return Tasks.FirstOrDefault(t => t.Id == taskId);
        }
    }

    private void ScheduleWorkers()
    {
        _ = Task.Run(async () =>
        {
            await _schedulerLock.WaitAsync();
            try
            {
                while (Volatile.Read(ref _activeWorkers) < _maxConcurrent)
                {
                    DownloadTaskItem? next;
                    lock (_tasksLock)
                    {
                        next = Tasks.FirstOrDefault(t => t.Status == DownloadStatus.Queued);
                    }

                    if (next is null)
                    {
                        break;
                    }

                    RunOnUiThread(() =>
                    {
                        next.Status = DownloadStatus.FetchingStreams;
                        next.StatusDetail = "Starting...";
                    });

                    Interlocked.Increment(ref _activeWorkers);
                    _ = ProcessTaskAsync(next);
                }
            }
            finally
            {
                _schedulerLock.Release();
            }
        });
    }

    private async Task ProcessTaskAsync(DownloadTaskItem task)
    {
        var run = new ActiveTaskRun();
        _activeRuns[task.Id] = run;

        try
        {
            var progress = new Progress<DownloadProgressUpdate>(update =>
            {
                if (run.IsPaused || run.IsCancelled || run.IsFinished || run.Cts.IsCancellationRequested)
                {
                    return;
                }

                RunOnUiThread(() =>
                {
                    lock (run)
                    {
                        if (run.IsPaused || run.IsCancelled || run.IsFinished || run.Cts.IsCancellationRequested)
                        {
                            return;
                        }

                        task.Status = update.Status;
                        task.ProgressPercentage = update.Percentage;
                        task.DownloadedBytes = update.DownloadedBytes;
                        task.TotalBytes = update.TotalBytes;
                        task.BytesPerSecond = update.BytesPerSecond;
                        task.EstimatedRemaining = update.EstimatedRemaining;
                        task.StatusDetail = update.Detail;
                    }
                });

                RaiseActivityChanged();
            });

            await _downloadEngine.ExecuteDownloadAsync(task, progress, run.Cts.Token);

            var aborted = false;
            RunOnUiThread(() =>
            {
                lock (run)
                {
                    if (run.IsPaused || run.IsCancelled || run.Cts.IsCancellationRequested)
                    {
                        aborted = true;
                        return;
                    }

                    run.IsFinished = true;
                    task.Status = DownloadStatus.Completed;
                    task.ProgressPercentage = 100;
                    task.BytesPerSecond = 0;
                    task.EstimatedRemaining = TimeSpan.Zero;
                    task.StatusDetail = "Completed";
                    task.CompletedAt = DateTimeOffset.UtcNow;
                }
            });

            if (aborted)
            {
                return;
            }

            await _storage.SaveQueueItemAsync(task);
            await RecordHistorySafeAsync(task);

            if (_settingsService.Current.EnableNotifications)
            {
                _notificationService.NotifyDownloadCompleted(task.Title, task.OutputFilePath);
            }

            if (_settingsService.Current.OpenDestinationFolderOnFinish && _fileManagement is not null)
            {
                bool allDone;
                lock (_tasksLock)
                {
                    allDone = !Tasks.Any(t => t.Id != task.Id && t.Status is
                        DownloadStatus.Queued or DownloadStatus.FetchingStreams or
                        DownloadStatus.Downloading or DownloadStatus.Converting or DownloadStatus.Tagging);
                }

                if (allDone)
                {
                    var folderToOpen = !string.IsNullOrWhiteSpace(task.OutputFilePath)
                        ? Path.GetDirectoryName(task.OutputFilePath)
                        : _lastBatchOutputFolder ?? _settingsService.Current.DefaultDownloadDirectory;

                    if (!string.IsNullOrWhiteSpace(folderToOpen))
                    {
                        _fileManagement.TryOpenDirectory(folderToOpen, out _);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException || ex is AppDownloadException { Category: ErrorCategory.Cancelled })
        {
            run.IsFinished = true;
            var isPaused = run.IsPaused;
            RunOnUiThread(() =>
            {
                lock (run)
                {
                    // Do not overwrite if the task has already been resumed by the user
                    if (isPaused && task.Status != DownloadStatus.Paused)
                    {
                        return;
                    }

                    task.Status = isPaused ? DownloadStatus.Paused : DownloadStatus.Cancelled;
                    task.BytesPerSecond = 0;
                    task.EstimatedRemaining = null;
                    task.StatusDetail = isPaused ? "Paused" : "Cancelled";
                }
            });

            await _storage.SaveQueueItemAsync(task);
            if (!isPaused)
            {
                await RecordHistorySafeAsync(task);
            }
        }
        catch (Exception ex)
        {
            run.IsFinished = true;
            var category = ex is AppDownloadException ade ? ade.Category : ErrorCategory.Unknown;
            var autoRetryCap = Math.Min(_settingsService.Current.AutomaticRetryCount, _settingsService.Current.MaxRetryAttempts);
            var canAutoRetry = category == ErrorCategory.NetworkFailure && task.RetryCount < autoRetryCap;

            if (canAutoRetry)
            {
                _logger.LogWarning(ex, "Transient failure for task {TaskId}; auto-retrying ({Retry}/{Max}).",
                    task.Id, task.RetryCount + 1, autoRetryCap);

                RunOnUiThread(() =>
                {
                    lock (run)
                    {
                        task.RetryCount++;
                        task.Status = DownloadStatus.Queued;
                        task.BytesPerSecond = 0;
                        task.StatusDetail = $"Retrying ({task.RetryCount}/{autoRetryCap})...";
                    }
                });

                await _storage.SaveQueueItemAsync(task);
            }
            else
            {
                _logger.LogError(ex, "Download task {TaskId} failed with {Category}.", task.Id, category);

                RunOnUiThread(() =>
                {
                    lock (run)
                    {
                        task.Status = DownloadStatus.Failed;
                        task.BytesPerSecond = 0;
                        task.EstimatedRemaining = null;
                        task.ErrorCategory = category;
                        task.ErrorMessage = ex.Message;
                        task.StatusDetail = "Failed";
                        task.CompletedAt = DateTimeOffset.UtcNow;
                    }
                });

                await _storage.SaveQueueItemAsync(task);
                await RecordHistorySafeAsync(task);

                if (_settingsService.Current.EnableNotifications)
                {
                    _notificationService.NotifyDownloadFailed(task.Title, ex.Message);
                }
            }
        }
        finally
        {
            _activeRuns.TryRemove(new KeyValuePair<Guid, ActiveTaskRun>(task.Id, run));
            run.Cts.Dispose();
            Interlocked.Decrement(ref _activeWorkers);
            RaiseActivityChanged();
            ScheduleWorkers();
        }
    }

    private async Task RecordHistorySafeAsync(DownloadTaskItem task)
    {
        try
        {
            var entry = new DownloadHistoryEntry
            {
                Id = task.Id,
                VideoId = task.VideoId,
                SourceUrl = task.SourceUrl,
                Title = task.Title,
                ChannelName = task.ChannelName,
                ThumbnailUrl = task.ThumbnailUrl,
                Format = task.FormatLabel,
                Quality = task.QualityLabel,
                FileSizeBytes = task.TotalBytes > 0 ? task.TotalBytes : task.DownloadedBytes,
                Duration = task.Duration,
                Status = task.Status,
                OutputFilePath = task.OutputFilePath,
                PlaylistTitle = task.Options.PlaylistTitle,
                ErrorMessage = task.ErrorMessage,
                SerializedOptionsJson = JsonSerializer.Serialize(task.Options, JsonOptions),
                Timestamp = DateTimeOffset.UtcNow
            };

            await _storage.AddHistoryEntryAsync(entry);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist history entry for task {TaskId}", task.Id);
        }
    }

    private async Task PersistSafeAsync(DownloadTaskItem task)
    {
        try
        {
            await _storage.SaveQueueItemAsync(task);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist queue state for task {TaskId}", task.Id);
        }
    }

    private void RaiseActivityChanged() => QueueActivityChanged?.Invoke(this, EventArgs.Empty);

    private static void RunOnUiThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            dispatcher.Invoke(action);
        }
    }
}
