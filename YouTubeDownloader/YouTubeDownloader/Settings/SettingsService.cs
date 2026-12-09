using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using YouTubeDownloader.Logging;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.Settings;

public sealed class SettingsService : ISettingsService
{
    private readonly string _settingsFilePath;
    private readonly ILogger<SettingsService> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public AppSettings Current { get; private set; }
    public event EventHandler<AppSettings>? SettingsChanged;

    public SettingsService(ILogger<SettingsService> logger, string? customSettingsPath = null)
    {
        _logger = logger;
        _settingsFilePath = customSettingsPath ?? GetDefaultSettingsPath();
        Current = CreateDefaults();
    }

    public static string GetDefaultSettingsPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "YouDM", "YouTubeDownloader", "settings.json");
    }

    public static AppSettings CreateDefaults()
    {
        var videosFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        var defaultDownloads = string.IsNullOrWhiteSpace(videosFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "YouTubeDownloader")
            : Path.Combine(videosFolder, "YouDM");

        return new AppSettings
        {
            DefaultDownloadDirectory = defaultDownloads,
            LogDirectory = LoggerConfigurator.GetDefaultLogDirectory()
        };
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(_settingsFilePath))
            {
                Current = CreateDefaults();
                Directory.CreateDirectory(Current.DefaultDownloadDirectory);
                await SaveAsync(Current, cancellationToken);
                return;
            }

            await using var stream = File.OpenRead(_settingsFilePath);
            var loaded = await JsonSerializer.DeserializeAsync<AppSettings>(stream, JsonOptions, cancellationToken);
            if (loaded is not null)
            {
                if (string.IsNullOrWhiteSpace(loaded.DefaultDownloadDirectory))
                {
                    loaded.DefaultDownloadDirectory = CreateDefaults().DefaultDownloadDirectory;
                }

                if (string.IsNullOrWhiteSpace(loaded.LogDirectory))
                {
                    loaded.LogDirectory = LoggerConfigurator.GetDefaultLogDirectory();
                }

                loaded.MaxSimultaneousDownloads = Math.Clamp(loaded.MaxSimultaneousDownloads, 1, 8);
                loaded.MaxConcurrentConversions = Math.Clamp(loaded.MaxConcurrentConversions, 1, 8);
                loaded.AutomaticRetryCount = Math.Clamp(loaded.AutomaticRetryCount, 0, 10);
                loaded.NetworkTimeoutSeconds = Math.Clamp(loaded.NetworkTimeoutSeconds, 10, 600);
                loaded.MaxRetryAttempts = Math.Clamp(loaded.MaxRetryAttempts, 0, 15);
                Current = loaded;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load settings from {Path}; falling back to defaults.", _settingsFilePath);
            Current = CreateDefaults();
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        if (!ValidatePath(settings.DefaultDownloadDirectory, mustExist: false, out var dirError))
        {
            throw new ArgumentException(dirError ?? "Invalid download directory.");
        }

        if (!ValidatePath(settings.LogDirectory, mustExist: false, out var logError))
        {
            throw new ArgumentException(logError ?? "Invalid log directory.");
        }

        if (!string.IsNullOrWhiteSpace(settings.FFmpegPath) &&
            !ValidateFFmpegPath(settings.FFmpegPath, out var ffmpegError))
        {
            throw new ArgumentException(ffmpegError ?? "Invalid FFmpeg path.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_settingsFilePath)!);
        Directory.CreateDirectory(settings.DefaultDownloadDirectory);
        Directory.CreateDirectory(settings.LogDirectory);

        await using var stream = File.Create(_settingsFilePath);
        await JsonSerializer.SerializeAsync(stream, settings, JsonOptions, cancellationToken);

        Current = settings;
        SettingsChanged?.Invoke(this, settings);
    }

    public bool ValidatePath(string? path, bool mustExist, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            errorMessage = "Directory path cannot be empty.";
            return false;
        }

        try
        {
            var trimmed = path.Trim();
            if (!Path.IsPathFullyQualified(trimmed))
            {
                errorMessage = "Path must be a full rooted directory path.";
                return false;
            }

            var full = Path.GetFullPath(trimmed);
            if (!Path.IsPathRooted(full))
            {
                errorMessage = "Path must be a rooted directory path.";
                return false;
            }

            if (mustExist && !Directory.Exists(full))
            {
                errorMessage = "Selected directory does not exist.";
                return false;
            }

            errorMessage = null;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = $"Invalid path: {ex.Message}";
            return false;
        }
    }

    public bool ValidateFFmpegPath(string? path, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            errorMessage = null;
            return true; // Optional: empty means auto-detect from PATH or app directory
        }

        try
        {
            var full = Path.GetFullPath(path.Trim());
            if (!File.Exists(full))
            {
                errorMessage = "FFmpeg executable file was not found at the specified path.";
                return false;
            }

            if (!Path.GetFileName(full).Equals("ffmpeg.exe", StringComparison.OrdinalIgnoreCase) &&
                !Path.GetFileName(full).Equals("ffmpeg", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = "Selected executable must be ffmpeg.exe.";
                return false;
            }

            errorMessage = null;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = $"Invalid FFmpeg path: {ex.Message}";
            return false;
        }
    }
}
