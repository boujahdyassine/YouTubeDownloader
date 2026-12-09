namespace YouTubeDownloader.Models;

public sealed class DownloadHistoryEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string VideoId { get; init; } = string.Empty;
    public string SourceUrl { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ChannelName { get; init; } = string.Empty;
    public string ThumbnailUrl { get; init; } = string.Empty;
    public string Format { get; init; } = string.Empty;
    public string Quality { get; init; } = string.Empty;
    public long FileSizeBytes { get; init; }
    public TimeSpan? Duration { get; init; }
    public DownloadStatus Status { get; init; }
    public string? OutputFilePath { get; init; }
    public string? PlaylistTitle { get; init; }
    public string? ErrorMessage { get; init; }
    public string SerializedOptionsJson { get; init; } = string.Empty;
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

public sealed class LibraryItem
{
    public string FilePath { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ChannelName { get; init; } = string.Empty;
    public string Format { get; init; } = string.Empty;
    public long FileSizeBytes { get; init; }
    public TimeSpan? Duration { get; init; }
    public DateTimeOffset DownloadedAt { get; init; }
    public LibraryCategory Category { get; init; }
    public string? PlaylistFolder { get; init; }
    public string? ThumbnailUrl { get; init; }
}

public sealed class DashboardStats
{
    public int TotalVideosDownloaded { get; init; }
    public int TotalPlaylistsDownloaded { get; init; }
    public long TotalStorageBytes { get; init; }
    public int ActiveDownloadsCount { get; init; }
    public int CompletedDownloadsCount { get; init; }
    public IReadOnlyList<DownloadHistoryEntry> RecentDownloads { get; init; } = Array.Empty<DownloadHistoryEntry>();
}

public sealed class UpdateCheckResult
{
    public bool IsUpdateAvailable { get; init; }
    public string CurrentVersion { get; init; } = "1.0.0";
    public string LatestVersion { get; init; } = "1.0.0";
    public string? ReleaseNotesUrl { get; init; }
    public string? ReleaseNotesBody { get; init; }
    public string StatusMessage { get; init; } = string.Empty;
}
