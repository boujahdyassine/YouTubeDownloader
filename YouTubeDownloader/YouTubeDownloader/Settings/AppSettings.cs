using YouTubeDownloader.Models;

namespace YouTubeDownloader.Settings;

public sealed class AppSettings
{
    // General
    public AppLanguage Language { get; set; } = AppLanguage.English;
    public bool LaunchAtStartup { get; set; }
    public bool MinimizeToTray { get; set; } = true;
    public bool EnableNotifications { get; set; } = true;
    public bool ConfirmBeforeDelete { get; set; } = true;
    public bool ConfirmBeforeExit { get; set; }
    public bool OpenDestinationFolderOnFinish { get; set; }

    // Downloads
    public string DefaultDownloadDirectory { get; set; } = string.Empty;
    public MediaMode DefaultMediaMode { get; set; } = MediaMode.Video;
    public VideoFormat DefaultVideoFormat { get; set; } = VideoFormat.Mp4;
    public VideoQualityPreset DefaultVideoQuality { get; set; } = VideoQualityPreset.P1080;
    public bool PreferHighestFps { get; set; } = true;
    public AudioFormat DefaultAudioFormat { get; set; } = AudioFormat.Mp3;
    public AudioBitratePreset DefaultAudioBitrate { get; set; } = AudioBitratePreset.Kbps320;
    public int MaxSimultaneousDownloads { get; set; } = 3;
    public int MaxConcurrentConversions { get; set; } = 2;
    public int AutomaticRetryCount { get; set; } = 2;
    public string FileNameTemplate { get; set; } = "{title}";
    public bool AvoidDuplicates { get; set; } = true;
    public DuplicateHandlingMode DuplicateHandling { get; set; } = DuplicateHandlingMode.Rename;
    public bool PreservePlaylistOrdering { get; set; } = true;
    public bool SquareAlbumArt { get; set; } = true;
    public bool AutoNewlineOnBulkPaste { get; set; } = true;

    // Appearance
    public AppThemeMode Theme { get; set; } = AppThemeMode.Dark;
    public string AccentColorHex { get; set; } = "#8B5CF6";
    public LayoutDensity Density { get; set; } = LayoutDensity.Comfortable;

    // Advanced
    public string FFmpegPath { get; set; } = string.Empty;
    public string DownloadEngineLocation { get; set; } = "Built-in (YoutubeExplode)";
    public int NetworkTimeoutSeconds { get; set; } = 60;
    public int MaxRetryAttempts { get; set; } = 5;
    public string LogDirectory { get; set; } = string.Empty;
}
