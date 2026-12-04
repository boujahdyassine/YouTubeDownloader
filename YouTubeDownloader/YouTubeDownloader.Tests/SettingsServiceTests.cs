using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using YouTubeDownloader.Models;
using YouTubeDownloader.Settings;

namespace YouTubeDownloader.Tests;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _tempDir;

    public SettingsServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"ytdl_settings_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task SaveAndLoadAsync_PersistsAllSettingsAcrossInstances()
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        var downloadDir = Path.Combine(_tempDir, "Downloads");
        var logDir = Path.Combine(_tempDir, "Logs");

        var writer = new SettingsService(NullLogger<SettingsService>.Instance, settingsPath);
        var custom = new AppSettings
        {
            Language = AppLanguage.French,
            Theme = AppThemeMode.Light,
            AccentColorHex = "#3B82F6",
            MaxSimultaneousDownloads = 5,
            DefaultDownloadDirectory = downloadDir,
            LogDirectory = logDir,
            FileNameTemplate = "{channel} - {title}"
        };

        await writer.SaveAsync(custom);

        var reader = new SettingsService(NullLogger<SettingsService>.Instance, settingsPath);
        await reader.LoadAsync();

        Assert.Equal(AppLanguage.French, reader.Current.Language);
        Assert.Equal(AppThemeMode.Light, reader.Current.Theme);
        Assert.Equal("#3B82F6", reader.Current.AccentColorHex);
        Assert.Equal(5, reader.Current.MaxSimultaneousDownloads);
        Assert.Equal(downloadDir, reader.Current.DefaultDownloadDirectory);
        Assert.Equal("{channel} - {title}", reader.Current.FileNameTemplate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("relative/path")]
    public void ValidatePath_InvalidPaths_ReturnsFalse(string candidate)
    {
        var service = new SettingsService(NullLogger<SettingsService>.Instance, Path.Combine(_tempDir, "s.json"));
        var valid = service.ValidatePath(candidate, mustExist: false, out var error);

        Assert.False(valid);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void ValidateFFmpegPath_NonExistentFile_ReturnsFalse()
    {
        var service = new SettingsService(NullLogger<SettingsService>.Instance, Path.Combine(_tempDir, "s.json"));
        var valid = service.ValidateFFmpegPath(Path.Combine(_tempDir, "missing_ffmpeg.exe"), out var error);

        Assert.False(valid);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
