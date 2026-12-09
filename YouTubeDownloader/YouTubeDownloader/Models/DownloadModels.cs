using CommunityToolkit.Mvvm.ComponentModel;

namespace YouTubeDownloader.Models;

public sealed class DownloadOptions
{
    public MediaMode Mode { get; set; } = MediaMode.Video;
    public VideoFormat VideoFormat { get; set; } = VideoFormat.Mp4;
    public VideoQualityPreset VideoQuality { get; set; } = VideoQualityPreset.P1080;
    public bool PreferHighestFps { get; set; } = true;
    public AudioFormat AudioFormat { get; set; } = AudioFormat.Mp3;
    public AudioBitratePreset AudioBitrate { get; set; } = AudioBitratePreset.Kbps320;
    public string? PreferredAudioLanguageCode { get; set; }
    public bool DownloadSubtitles { get; set; }
    public string? SubtitleLanguageCode { get; set; } = "en";
    public bool EmbedMetadata { get; set; } = true;
    public bool EmbedThumbnail { get; set; } = true;
    public bool SquareAlbumArt { get; set; } = true;
    public string OutputDirectory { get; set; } = string.Empty;
    public string FileNameTemplate { get; set; } = "{title}";
    public bool AvoidDuplicates { get; set; } = true;
    public DuplicateHandlingMode DuplicateHandling { get; set; } = DuplicateHandlingMode.Rename;
    public bool PreservePlaylistOrder { get; set; } = true;
    public int? PlaylistIndex { get; set; }
    public string? PlaylistTitle { get; set; }

    public string FormatDisplay => Mode == MediaMode.Video
        ? VideoFormat.ToString().ToUpperInvariant()
        : AudioFormat == AudioFormat.SourceAudio
            ? "SOURCE"
            : AudioFormat.ToString().ToUpperInvariant();

    public string QualityDisplay => Mode == MediaMode.Video
        ? VideoQuality switch
        {
            VideoQualityPreset.BestAvailable => "Best",
            VideoQualityPreset.P2160 => "2160p",
            VideoQualityPreset.P1440 => "1440p",
            VideoQualityPreset.P1080 => "1080p",
            VideoQualityPreset.P720 => "720p",
            VideoQualityPreset.P480 => "480p",
            VideoQualityPreset.P360 => "360p",
            VideoQualityPreset.LowestAvailable => "Lowest",
            _ => "Auto"
        }
        : AudioFormat == AudioFormat.SourceAudio
            ? "Source"
            : AudioBitrate switch
            {
                AudioBitratePreset.BestAvailable => "Source",
                AudioBitratePreset.Kbps320 => "320 kbps",
                AudioBitratePreset.Kbps256 => "256 kbps",
                AudioBitratePreset.Kbps192 => "192 kbps",
                AudioBitratePreset.Kbps128 => "128 kbps",
                _ => "Auto"
            };
}

public sealed partial class DownloadTaskItem : ObservableObject
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string VideoId { get; init; } = string.Empty;
    public string SourceUrl { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string ChannelName { get; init; } = string.Empty;
    public string ThumbnailUrl { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public DateTimeOffset? UploadDate { get; init; }
    public TimeSpan? Duration { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DownloadOptions Options { get; init; } = new();

    [ObservableProperty]
    private DownloadStatus _status = DownloadStatus.Queued;

    [ObservableProperty]
    private double _progressPercentage;

    [ObservableProperty]
    private long _downloadedBytes;

    [ObservableProperty]
    private long _totalBytes;

    [ObservableProperty]
    private double _bytesPerSecond;

    [ObservableProperty]
    private TimeSpan? _estimatedRemaining;

    [ObservableProperty]
    private string? _outputFilePath;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private ErrorCategory? _errorCategory;

    [ObservableProperty]
    private int _retryCount;

    [ObservableProperty]
    private string _statusDetail = string.Empty;

    [ObservableProperty]
    private DateTimeOffset? _completedAt;

    public string FormatLabel => Options.FormatDisplay;
    public string QualityLabel => Options.QualityDisplay;

    public bool CanPause => Status is DownloadStatus.Downloading or DownloadStatus.FetchingStreams;
    public bool CanResume => Status is DownloadStatus.Paused;
    public bool CanCancel => Status is DownloadStatus.Queued or DownloadStatus.FetchingStreams or DownloadStatus.Downloading or DownloadStatus.Converting or DownloadStatus.Tagging or DownloadStatus.Paused;
    public bool CanRetry => Status is DownloadStatus.Failed or DownloadStatus.Cancelled;
    public bool CanOpenFolder => Status == DownloadStatus.Completed && !string.IsNullOrWhiteSpace(OutputFilePath);

    partial void OnStatusChanged(DownloadStatus value)
    {
        OnPropertyChanged(nameof(CanPause));
        OnPropertyChanged(nameof(CanResume));
        OnPropertyChanged(nameof(CanCancel));
        OnPropertyChanged(nameof(CanRetry));
        OnPropertyChanged(nameof(CanOpenFolder));
    }

    partial void OnOutputFilePathChanged(string? value)
    {
        OnPropertyChanged(nameof(CanOpenFolder));
    }
}
