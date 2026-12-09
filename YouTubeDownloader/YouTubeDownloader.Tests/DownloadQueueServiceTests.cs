using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;
using YouTubeDownloader.Settings;

namespace YouTubeDownloader.Tests;

public sealed class DownloadQueueServiceTests
{
    private static DownloadQueueService CreateQueueService(
        Mock<IDownloadEngine>? engineMock = null,
        Mock<IStorageRepository>? storageMock = null,
        AppSettings? settings = null)
    {
        engineMock ??= new Mock<IDownloadEngine>();
        storageMock ??= new Mock<IStorageRepository>();

        storageMock.Setup(s => s.InitializeAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        storageMock.Setup(s => s.LoadPersistedQueueAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<DownloadTaskItem>());
        storageMock.Setup(s => s.SaveQueueItemAsync(It.IsAny<DownloadTaskItem>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        storageMock.Setup(s => s.AddHistoryEntryAsync(It.IsAny<DownloadHistoryEntry>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        storageMock.Setup(s => s.DeleteQueueItemAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var settingsMock = new Mock<ISettingsService>();
        settingsMock.SetupGet(s => s.Current).Returns(settings ?? new AppSettings
        {
            DefaultDownloadDirectory = Path.GetTempPath(),
            MaxSimultaneousDownloads = 2,
            AutomaticRetryCount = 1,
            MaxRetryAttempts = 3,
            EnableNotifications = false
        });

        var notifyMock = new Mock<INotificationService>();

        return new DownloadQueueService(
            engineMock.Object,
            storageMock.Object,
            settingsMock.Object,
            notifyMock.Object,
            NullLogger<DownloadQueueService>.Instance);
    }

    [Fact]
    public async Task EnqueueAsync_PreventsDuplicateTasks_WhenAvoidDuplicatesIsEnabled()
    {
        var engineMock = new Mock<IDownloadEngine>();
        var tcs = new TaskCompletionSource();
        engineMock.Setup(e => e.ExecuteDownloadAsync(It.IsAny<DownloadTaskItem>(), It.IsAny<IProgress<DownloadProgressUpdate>>(), It.IsAny<CancellationToken>()))
            .Returns(async (DownloadTaskItem _, IProgress<DownloadProgressUpdate> _, CancellationToken ct) =>
            {
                await tcs.Task.WaitAsync(ct);
            });

        var queue = CreateQueueService(engineMock);
        await queue.InitializeAsync();

        var first = new DownloadTaskItem
        {
            VideoId = "abc12345678",
            SourceUrl = "https://www.youtube.com/watch?v=abc12345678",
            Title = "Test Video",
            Options = new DownloadOptions { AvoidDuplicates = true, OutputDirectory = Path.GetTempPath() }
        };

        var duplicate = new DownloadTaskItem
        {
            VideoId = "abc12345678",
            SourceUrl = "https://www.youtube.com/watch?v=abc12345678",
            Title = "Test Video",
            Options = new DownloadOptions { AvoidDuplicates = true, OutputDirectory = Path.GetTempPath() }
        };

        await queue.EnqueueAsync(first);
        await queue.EnqueueAsync(duplicate);

        Assert.Single(queue.Tasks);
        tcs.SetResult();
    }

    [Fact]
    public async Task Cancel_SetsStatusToCancelled_AndRecordsHistory()
    {
        var engineMock = new Mock<IDownloadEngine>();
        var storageMock = new Mock<IStorageRepository>();
        var started = new TaskCompletionSource();

        engineMock.Setup(e => e.ExecuteDownloadAsync(It.IsAny<DownloadTaskItem>(), It.IsAny<IProgress<DownloadProgressUpdate>>(), It.IsAny<CancellationToken>()))
            .Returns(async (DownloadTaskItem _, IProgress<DownloadProgressUpdate> _, CancellationToken ct) =>
            {
                started.TrySetResult();
                await Task.Delay(TimeSpan.FromSeconds(15), ct);
            });

        var queue = CreateQueueService(engineMock, storageMock);
        await queue.InitializeAsync();

        var task = new DownloadTaskItem
        {
            VideoId = "xyz12345678",
            SourceUrl = "https://www.youtube.com/watch?v=xyz12345678",
            Title = "Long Video",
            Options = new DownloadOptions { OutputDirectory = Path.GetTempPath() }
        };

        await queue.EnqueueAsync(task);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(3));

        queue.Cancel(task.Id);
        await Task.Delay(150);

        Assert.Equal(DownloadStatus.Cancelled, task.Status);
        storageMock.Verify(s => s.AddHistoryEntryAsync(
            It.Is<DownloadHistoryEntry>(h => h.Id == task.Id && h.Status == DownloadStatus.Cancelled),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task PauseAndResume_TransitionsTaskStateProperly()
    {
        var engineMock = new Mock<IDownloadEngine>();
        var firstRunStarted = new TaskCompletionSource();
        var secondRunStarted = new TaskCompletionSource();
        var runCount = 0;

        engineMock.Setup(e => e.ExecuteDownloadAsync(It.IsAny<DownloadTaskItem>(), It.IsAny<IProgress<DownloadProgressUpdate>>(), It.IsAny<CancellationToken>()))
            .Returns(async (DownloadTaskItem _, IProgress<DownloadProgressUpdate> progress, CancellationToken ct) =>
            {
                var current = Interlocked.Increment(ref runCount);
                progress.Report(new DownloadProgressUpdate(DownloadStatus.Downloading, 25, 250, 1000, 5000, TimeSpan.FromSeconds(2), "Downloading"));
                if (current == 1)
                {
                    firstRunStarted.TrySetResult();
                    await Task.Delay(TimeSpan.FromSeconds(15), ct);
                }
                else
                {
                    secondRunStarted.TrySetResult();
                }
            });

        var queue = CreateQueueService(engineMock);
        await queue.InitializeAsync();

        var task = new DownloadTaskItem
        {
            VideoId = "pause123456",
            SourceUrl = "https://www.youtube.com/watch?v=pause123456",
            Title = "Pausable Video",
            Options = new DownloadOptions { OutputDirectory = Path.GetTempPath() }
        };

        await queue.EnqueueAsync(task);
        await firstRunStarted.Task.WaitAsync(TimeSpan.FromSeconds(3));
        await Task.Delay(80);

        queue.Pause(task.Id);
        await Task.Delay(120);
        Assert.Equal(DownloadStatus.Paused, task.Status);

        queue.Resume(task.Id);
        await secondRunStarted.Task.WaitAsync(TimeSpan.FromSeconds(3));
        for (var i = 0; i < 40 && task.Status != DownloadStatus.Completed; i++)
        {
            await Task.Delay(50);
        }
        Assert.Equal(DownloadStatus.Completed, task.Status);
    }

    [Fact]
    public async Task RetryAllFailedAsync_And_BuildErrorReport_HandleFailedTasks()
    {
        var engineMock = new Mock<IDownloadEngine>();
        var shouldFail = true;

        engineMock.Setup(e => e.ExecuteDownloadAsync(It.IsAny<DownloadTaskItem>(), It.IsAny<IProgress<DownloadProgressUpdate>>(), It.IsAny<CancellationToken>()))
            .Returns((DownloadTaskItem _, IProgress<DownloadProgressUpdate> _, CancellationToken _) =>
            {
                if (shouldFail)
                {
                    throw new AppDownloadException(ErrorCategory.ContentUnavailable, "Video removed");
                }

                return Task.CompletedTask;
            });

        var queue = CreateQueueService(engineMock);
        await queue.InitializeAsync();

        var task = new DownloadTaskItem
        {
            VideoId = "fail1234567",
            SourceUrl = "https://www.youtube.com/watch?v=fail1234567",
            Title = "Broken Video",
            Options = new DownloadOptions { OutputDirectory = Path.GetTempPath() }
        };

        await queue.EnqueueAsync(task);
        for (var i = 0; i < 40 && task.Status != DownloadStatus.Failed; i++)
        {
            await Task.Delay(50);
        }

        Assert.Equal(DownloadStatus.Failed, task.Status);

        var report = queue.BuildErrorReport();
        Assert.Contains("Broken Video", report);
        Assert.Contains("Video removed", report);

        shouldFail = false;
        await queue.RetryAllFailedAsync();
        for (var i = 0; i < 40 && task.Status != DownloadStatus.Completed; i++)
        {
            await Task.Delay(50);
        }

        Assert.Equal(DownloadStatus.Completed, task.Status);
    }
}
