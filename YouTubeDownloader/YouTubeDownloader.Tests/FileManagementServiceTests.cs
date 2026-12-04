using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;
using YouTubeDownloader.Helpers;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;
using YouTubeDownloader.Settings;

namespace YouTubeDownloader.Tests;

public sealed class FileManagementServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly FileManagementService _service;

    public FileManagementServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"ytdl_file_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);

        var settingsMock = new Mock<ISettingsService>();
        settingsMock.SetupGet(s => s.Current).Returns(new AppSettings
        {
            DefaultDownloadDirectory = _tempDir
        });

        _service = new FileManagementService(settingsMock.Object, NullLogger<FileManagementService>.Instance);
    }

    [Fact]
    public void BuildFileName_SanitizesIllegalCharacters_AndAppliesPlaylistIndex()
    {
        var result = FileNameHelper.BuildFileName(
            "{title}",
            "My Video: Part 1 / Test?",
            "Test Channel",
            "abc12345678",
            "1080p",
            "MP4",
            playlistIndex: 7,
            preservePlaylistOrdering: true);

        Assert.StartsWith("007 - ", result);
        Assert.DoesNotContain(":", result);
        Assert.DoesNotContain("/", result);
        Assert.DoesNotContain("?", result);
    }

    [Fact]
    public void PrepareOutputPath_AvoidDuplicates_AppendsNumberSuffixWhenFileExists()
    {
        var existing = Path.Combine(_tempDir, "Sample Video.mp4");
        File.WriteAllText(existing, "placeholder");

        var task = new DownloadTaskItem
        {
            VideoId = "id123456789",
            Title = "Sample Video",
            ChannelName = "Channel",
            Options = new DownloadOptions
            {
                OutputDirectory = _tempDir,
                AvoidDuplicates = true,
                FileNameTemplate = "{title}"
            }
        };

        var resolved = _service.PrepareOutputPath(task, "mp4");

        Assert.Equal(Path.Combine(_tempDir, "Sample Video (1).mp4"), resolved);
    }

    [Fact]
    public void ScanLibrary_CategorizesVideosAudioAndPlaylists()
    {
        var videoPath = Path.Combine(_tempDir, "clip.mp4");
        var audioPath = Path.Combine(_tempDir, "song.mp3");
        var playlistDir = Path.Combine(_tempDir, "My Playlist");
        Directory.CreateDirectory(playlistDir);
        var playlistVideo = Path.Combine(playlistDir, "001 - Intro.mkv");

        File.WriteAllBytes(videoPath, new byte[128]);
        File.WriteAllBytes(audioPath, new byte[64]);
        File.WriteAllBytes(playlistVideo, new byte[256]);

        var items = _service.ScanLibrary(_tempDir, Array.Empty<DownloadHistoryEntry>());

        Assert.Equal(3, items.Count);
        Assert.Contains(items, i => i.FilePath == videoPath && i.Category == LibraryCategory.Videos);
        Assert.Contains(items, i => i.FilePath == audioPath && i.Category == LibraryCategory.Audio);
        Assert.Contains(items, i => i.FilePath == playlistVideo && i.Category == LibraryCategory.Playlists);
    }

    [Fact]
    public void TryDeleteFile_DeletesExistingFile()
    {
        var file = Path.Combine(_tempDir, "todelete.mp4");
        File.WriteAllText(file, "data");

        var ok = _service.TryDeleteFile(file, out var err);

        Assert.True(ok);
        Assert.Null(err);
        Assert.False(File.Exists(file));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
