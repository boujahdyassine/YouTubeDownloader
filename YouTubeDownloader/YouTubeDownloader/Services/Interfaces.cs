using System.Collections.ObjectModel;
using YouTubeDownloader.Models;
using YouTubeDownloader.Settings;

namespace YouTubeDownloader.Services;

public interface IYouTubeMetadataService
{
    Task<AnalysisResult> AnalyzeAsync(string url, CancellationToken cancellationToken = default);
}

public interface IDownloadEngine
{
    Task ExecuteDownloadAsync(
        DownloadTaskItem task,
        IProgress<DownloadProgressUpdate> progress,
        CancellationToken cancellationToken);
}

public sealed record DownloadProgressUpdate(
    DownloadStatus Status,
    double Percentage,
    long DownloadedBytes,
    long TotalBytes,
    double BytesPerSecond,
    TimeSpan? EstimatedRemaining,
    string Detail);

public interface IMediaProcessor
{
    Task<string?> ResolveFFmpegPathAsync(string? configuredPath, CancellationToken cancellationToken = default);
    Task<bool> IsFFmpegAvailableAsync(string? configuredPath, CancellationToken cancellationToken = default);
    Task<string> GetFFmpegVersionAsync(string? configuredPath, CancellationToken cancellationToken = default);
    void ApplyConversionLimit(int maxConcurrentConversions);

    Task MuxStreamsAsync(
        string videoInputPath,
        string audioInputPath,
        string outputPath,
        VideoFormat targetFormat,
        string? subtitlePath,
        TimeSpan? totalDuration,
        IProgress<double>? progress,
        CancellationToken cancellationToken);

    Task ConvertAudioAsync(
        string audioInputPath,
        string outputPath,
        AudioFormat targetFormat,
        AudioBitratePreset targetBitrate,
        TimeSpan? totalDuration,
        IProgress<double>? progress,
        CancellationToken cancellationToken);

    Task RemuxVideoAsync(
        string videoInputPath,
        string outputPath,
        VideoFormat targetFormat,
        string? subtitlePath,
        TimeSpan? totalDuration,
        IProgress<double>? progress,
        CancellationToken cancellationToken);
}

public interface IMetadataTaggingService
{
    Task EmbedTagsAsync(
        string filePath,
        DownloadTaskItem task,
        byte[]? thumbnailBytes,
        CancellationToken cancellationToken = default);
}

public interface ISettingsService
{
    AppSettings Current { get; }
    event EventHandler<AppSettings>? SettingsChanged;
    Task LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
    bool ValidatePath(string? path, bool mustExist, out string? errorMessage);
    bool ValidateFFmpegPath(string? path, out string? errorMessage);
}

public interface IStorageRepository
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DownloadTaskItem>> LoadPersistedQueueAsync(CancellationToken cancellationToken = default);
    Task SaveQueueItemAsync(DownloadTaskItem item, CancellationToken cancellationToken = default);
    Task DeleteQueueItemAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DownloadHistoryEntry>> LoadHistoryAsync(CancellationToken cancellationToken = default);
    Task AddHistoryEntryAsync(DownloadHistoryEntry entry, CancellationToken cancellationToken = default);
    Task DeleteHistoryEntryAsync(Guid entryId, CancellationToken cancellationToken = default);
    Task ClearHistoryAsync(CancellationToken cancellationToken = default);
}

public interface IDownloadQueueService
{
    ObservableCollection<DownloadTaskItem> Tasks { get; }
    int ActiveCount { get; }
    double TotalBytesPerSecond { get; }
    event EventHandler? QueueActivityChanged;

    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task EnqueueAsync(DownloadTaskItem task, CancellationToken cancellationToken = default);
    Task EnqueueRangeAsync(IEnumerable<DownloadTaskItem> tasks, CancellationToken cancellationToken = default);
    void Pause(Guid taskId);
    void Resume(Guid taskId);
    void Cancel(Guid taskId);
    Task RetryAsync(Guid taskId);
    Task RetryAllFailedAsync();
    string BuildErrorReport();
    Task RemoveAsync(Guid taskId);
    Task ClearCompletedAsync();
    void ApplyConcurrencyLimit(int maxSimultaneousDownloads);
}

public interface IFileManagementService
{
    bool HasSufficientDiskSpace(string directoryPath, long requiredBytes, out long availableBytes);
    bool TryEnsureDirectoryWritable(string directoryPath, out string? errorMessage);
    bool ShouldSkipExisting(DownloadTaskItem task, string extension, out string existingPath);
    string PrepareOutputPath(DownloadTaskItem task, string extension);
    string GetTempWorkingDirectory();
    IReadOnlyList<LibraryItem> ScanLibrary(string rootDirectory, IReadOnlyList<DownloadHistoryEntry> history);
    bool TryOpenFile(string filePath, out string? errorMessage);
    bool TryOpenFolderAndSelect(string filePath, out string? errorMessage);
    bool TryOpenDirectory(string directoryPath, out string? errorMessage);
    bool TryDeleteFile(string filePath, out string? errorMessage);
}

public interface ILocalizationService
{
    AppLanguage CurrentLanguage { get; }
    event EventHandler<AppLanguage>? LanguageChanged;
    void SetLanguage(AppLanguage language);
    string GetString(string key);
}

public interface IThemeService
{
    void ApplyTheme(AppThemeMode theme, string accentColorHex, LayoutDensity density);
}

public interface IStartupService
{
    bool IsStartupEnabled();
    void SetStartupEnabled(bool enabled);
}

public interface INotificationService
{
    void NotifyDownloadCompleted(string title, string? filePath);
    void NotifyDownloadFailed(string title, string reason);
}

public interface IUpdateService
{
    string CurrentVersion { get; }
    Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default);
}

public interface IDialogService
{
    string? BrowseFolder(string title, string? initialPath = null);
    string? BrowseExecutable(string title, string filter);
    string? SaveTextFile(string title, string defaultFileName, string content);
    void CopyToClipboard(string text);
    bool Confirm(string title, string message);
    void ShowError(string title, string message);
    void ShowInfo(string title, string message);
}
