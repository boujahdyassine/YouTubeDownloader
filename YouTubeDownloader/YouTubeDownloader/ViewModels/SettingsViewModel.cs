using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;
using YouTubeDownloader.Settings;

namespace YouTubeDownloader.ViewModels;

public sealed partial class SettingsViewModel : PageViewModelBase
{
    private readonly ISettingsService _settingsService;
    private readonly IThemeService _themeService;
    private readonly ILocalizationService _localizationService;
    private readonly IStartupService _startupService;
    private readonly IDownloadQueueService _queueService;
    private readonly IDialogService _dialogService;
    private readonly IMediaProcessor _mediaProcessor;

    // General
    [ObservableProperty] private AppLanguage _language;
    [ObservableProperty] private bool _launchAtStartup;
    [ObservableProperty] private bool _minimizeToTray;
    [ObservableProperty] private bool _enableNotifications;
    [ObservableProperty] private bool _confirmBeforeDelete;
    [ObservableProperty] private bool _confirmBeforeExit;
    [ObservableProperty] private bool _openDestinationFolderOnFinish;

    // Downloads
    [ObservableProperty] private string _defaultDownloadDirectory = string.Empty;
    [ObservableProperty] private MediaMode _defaultMediaMode;
    [ObservableProperty] private VideoFormat _defaultVideoFormat;
    [ObservableProperty] private VideoQualityPreset _defaultVideoQuality;
    [ObservableProperty] private bool _preferHighestFps;
    [ObservableProperty] private int _maxSimultaneousDownloads;
    [ObservableProperty] private int _maxConcurrentConversions;
    [ObservableProperty] private int _automaticRetryCount;
    [ObservableProperty] private string _fileNameTemplate = "{title}";
    [ObservableProperty] private DuplicateHandlingMode _duplicateHandling = DuplicateHandlingMode.Rename;
    [ObservableProperty] private bool _preservePlaylistOrdering;
    [ObservableProperty] private bool _squareAlbumArt = true;
    [ObservableProperty] private bool _autoNewlineOnBulkPaste = true;

    // Appearance
    [ObservableProperty] private AppThemeMode _theme;
    [ObservableProperty] private string _accentColorHex = "#8B5CF6";
    [ObservableProperty] private LayoutDensity _density;

    // Advanced
    [ObservableProperty] private string _ffmpegPath = string.Empty;
    [ObservableProperty] private string _downloadEngineLocation = string.Empty;
    [ObservableProperty] private int _networkTimeoutSeconds;
    [ObservableProperty] private int _maxRetryAttempts;
    [ObservableProperty] private string _logDirectory = string.Empty;

    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private string _ffmpegStatusText = "Checking...";

    public IReadOnlyList<AppLanguage> LanguageOptions { get; } = [AppLanguage.English, AppLanguage.French, AppLanguage.Arabic];
    public IReadOnlyList<AppThemeMode> ThemeOptions { get; } = [AppThemeMode.Dark, AppThemeMode.Light];
    public IReadOnlyList<LayoutDensity> DensityOptions { get; } = [LayoutDensity.Comfortable, LayoutDensity.Compact];
    public IReadOnlyList<VideoFormat> VideoFormatOptions { get; } = [VideoFormat.Mp4, VideoFormat.Mkv, VideoFormat.WebM];
    public IReadOnlyList<DuplicateHandlingMode> DuplicateHandlingOptions { get; } =
        [DuplicateHandlingMode.Rename, DuplicateHandlingMode.Skip, DuplicateHandlingMode.Overwrite];
    public IReadOnlyList<VideoQualityPreset> VideoQualityOptions { get; } =
    [
        VideoQualityPreset.BestAvailable,
        VideoQualityPreset.P2160,
        VideoQualityPreset.P1440,
        VideoQualityPreset.P1080,
        VideoQualityPreset.P720,
        VideoQualityPreset.P480,
        VideoQualityPreset.P360
    ];
    public IReadOnlyList<string> AccentPalette { get; } = ["#8B5CF6", "#6366F1", "#3B82F6", "#10B981", "#F43F5E"];

    public SettingsViewModel(
        ISettingsService settingsService,
        IThemeService themeService,
        ILocalizationService localizationService,
        IStartupService startupService,
        IDownloadQueueService queueService,
        IDialogService dialogService,
        IMediaProcessor mediaProcessor)
    {
        _settingsService = settingsService;
        _themeService = themeService;
        _localizationService = localizationService;
        _startupService = startupService;
        _queueService = queueService;
        _dialogService = dialogService;
        _mediaProcessor = mediaProcessor;

        LoadFromCurrentSettings();
    }

    public override async Task OnNavigatedToAsync()
    {
        LoadFromCurrentSettings();
        FfmpegStatusText = await _mediaProcessor.GetFFmpegVersionAsync(FfmpegPath);
    }

    private void LoadFromCurrentSettings()
    {
        var s = _settingsService.Current;
        Language = s.Language;
        LaunchAtStartup = _startupService.IsStartupEnabled();
        MinimizeToTray = s.MinimizeToTray;
        EnableNotifications = s.EnableNotifications;
        ConfirmBeforeDelete = s.ConfirmBeforeDelete;
        ConfirmBeforeExit = s.ConfirmBeforeExit;
        OpenDestinationFolderOnFinish = s.OpenDestinationFolderOnFinish;

        DefaultDownloadDirectory = s.DefaultDownloadDirectory;
        DefaultMediaMode = s.DefaultMediaMode;
        DefaultVideoFormat = s.DefaultVideoFormat;
        DefaultVideoQuality = s.DefaultVideoQuality;
        PreferHighestFps = s.PreferHighestFps;
        MaxSimultaneousDownloads = s.MaxSimultaneousDownloads;
        MaxConcurrentConversions = s.MaxConcurrentConversions;
        AutomaticRetryCount = s.AutomaticRetryCount;
        FileNameTemplate = s.FileNameTemplate;
        DuplicateHandling = s.DuplicateHandling;
        PreservePlaylistOrdering = s.PreservePlaylistOrdering;
        SquareAlbumArt = s.SquareAlbumArt;
        AutoNewlineOnBulkPaste = s.AutoNewlineOnBulkPaste;

        Theme = s.Theme;
        AccentColorHex = s.AccentColorHex;
        Density = s.Density;

        FfmpegPath = s.FFmpegPath;
        DownloadEngineLocation = s.DownloadEngineLocation;
        NetworkTimeoutSeconds = s.NetworkTimeoutSeconds;
        MaxRetryAttempts = s.MaxRetryAttempts;
        LogDirectory = s.LogDirectory;
    }

    [RelayCommand]
    private void SelectAccentColor(string? hex)
    {
        if (!string.IsNullOrWhiteSpace(hex))
        {
            AccentColorHex = hex;
            _themeService.ApplyTheme(Theme, AccentColorHex, Density);
        }
    }

    [RelayCommand]
    private void BrowseDownloadDirectory()
    {
        var path = _dialogService.BrowseFolder("Select Default Download Directory", DefaultDownloadDirectory);
        if (!string.IsNullOrWhiteSpace(path))
        {
            DefaultDownloadDirectory = path;
        }
    }

    [RelayCommand]
    private void BrowseLogDirectory()
    {
        var path = _dialogService.BrowseFolder("Select Log Directory", LogDirectory);
        if (!string.IsNullOrWhiteSpace(path))
        {
            LogDirectory = path;
        }
    }

    [RelayCommand]
    private void BrowseFfmpeg()
    {
        var exe = _dialogService.BrowseExecutable("Select ffmpeg.exe", "FFmpeg Executable (ffmpeg.exe)|ffmpeg.exe|All Executables (*.exe)|*.exe");
        if (!string.IsNullOrWhiteSpace(exe))
        {
            FfmpegPath = exe;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;

        if (!_settingsService.ValidatePath(DefaultDownloadDirectory, mustExist: false, out var dirErr))
        {
            ErrorMessage = dirErr;
            return;
        }

        if (!_settingsService.ValidatePath(LogDirectory, mustExist: false, out var logErr))
        {
            ErrorMessage = logErr;
            return;
        }

        if (!_settingsService.ValidateFFmpegPath(FfmpegPath, out var ffmpegErr))
        {
            ErrorMessage = ffmpegErr;
            return;
        }

        var updated = new AppSettings
        {
            Language = Language,
            LaunchAtStartup = LaunchAtStartup,
            MinimizeToTray = MinimizeToTray,
            EnableNotifications = EnableNotifications,
            ConfirmBeforeDelete = ConfirmBeforeDelete,
            ConfirmBeforeExit = ConfirmBeforeExit,
            OpenDestinationFolderOnFinish = OpenDestinationFolderOnFinish,
            DefaultDownloadDirectory = DefaultDownloadDirectory.Trim(),
            DefaultMediaMode = DefaultMediaMode,
            DefaultVideoFormat = DefaultVideoFormat,
            DefaultVideoQuality = DefaultVideoQuality,
            PreferHighestFps = PreferHighestFps,
            MaxSimultaneousDownloads = Math.Clamp(MaxSimultaneousDownloads, 1, 8),
            MaxConcurrentConversions = Math.Clamp(MaxConcurrentConversions, 1, 8),
            AutomaticRetryCount = Math.Clamp(AutomaticRetryCount, 0, 10),
            FileNameTemplate = string.IsNullOrWhiteSpace(FileNameTemplate) ? "{title}" : FileNameTemplate.Trim(),
            AvoidDuplicates = DuplicateHandling != DuplicateHandlingMode.Overwrite,
            DuplicateHandling = DuplicateHandling,
            PreservePlaylistOrdering = PreservePlaylistOrdering,
            SquareAlbumArt = SquareAlbumArt,
            AutoNewlineOnBulkPaste = AutoNewlineOnBulkPaste,
            Theme = Theme,
            AccentColorHex = AccentColorHex,
            Density = Density,
            FFmpegPath = FfmpegPath.Trim(),
            DownloadEngineLocation = string.IsNullOrWhiteSpace(DownloadEngineLocation) ? "Built-in (YoutubeExplode)" : DownloadEngineLocation.Trim(),
            NetworkTimeoutSeconds = Math.Clamp(NetworkTimeoutSeconds, 10, 600),
            MaxRetryAttempts = Math.Clamp(MaxRetryAttempts, 0, 15),
            LogDirectory = LogDirectory.Trim()
        };

        await _settingsService.SaveAsync(updated);
        _startupService.SetStartupEnabled(LaunchAtStartup);
        _themeService.ApplyTheme(Theme, AccentColorHex, Density);
        _localizationService.SetLanguage(Language);
        _queueService.ApplyConcurrencyLimit(updated.MaxSimultaneousDownloads);
        _mediaProcessor.ApplyConversionLimit(updated.MaxConcurrentConversions);
        FfmpegStatusText = await _mediaProcessor.GetFFmpegVersionAsync(updated.FFmpegPath);

        StatusMessage = "Settings saved successfully.";
    }
}
