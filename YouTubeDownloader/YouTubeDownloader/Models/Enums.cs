namespace YouTubeDownloader.Models;

public enum YouTubeUrlType
{
    Unknown,
    Video,
    Playlist,
    Channel
}

public enum MediaMode
{
    Video,
    Audio
}

public enum VideoFormat
{
    Mp4,
    Mkv,
    WebM
}

public enum AudioFormat
{
    Mp3,
    M4a,
    Wav,
    Flac,
    Opus,
    Aac,
    Ogg,
    SourceAudio
}

public enum DuplicateHandlingMode
{
    Rename,
    Skip,
    Overwrite
}

public enum DurationFilterMode
{
    None,
    ShorterThanMinutes,
    LongerThanMinutes
}

public enum VideoQualityPreset
{
    BestAvailable,
    P2160,
    P1440,
    P1080,
    P720,
    P480,
    P360,
    LowestAvailable
}

public enum AudioBitratePreset
{
    BestAvailable,
    Kbps320,
    Kbps256,
    Kbps192,
    Kbps128
}

public enum DownloadStatus
{
    Queued,
    FetchingStreams,
    Downloading,
    Converting,
    Tagging,
    Paused,
    Completed,
    Failed,
    Cancelled
}

public enum AppThemeMode
{
    Dark,
    Light
}

public enum LayoutDensity
{
    Comfortable,
    Compact
}

public enum AppLanguage
{
    English,
    French,
    Arabic
}

public enum LibraryCategory
{
    All,
    Videos,
    Audio,
    Playlists
}

public enum ErrorCategory
{
    InvalidUrl,
    UnsupportedUrl,
    ContentUnavailable,
    NetworkFailure,
    PermissionDenied,
    InsufficientDiskSpace,
    ConversionFailed,
    MissingDependency,
    Cancelled,
    Unknown
}
