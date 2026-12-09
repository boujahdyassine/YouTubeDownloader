using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.Logging;
using YouTubeDownloader.Helpers;
using YouTubeDownloader.Models;

namespace YouTubeDownloader.Services;

public sealed class FileManagementService : IFileManagementService
{
    private static readonly HashSet<string> VideoExtensions = [".mp4", ".mkv", ".webm"];
    private static readonly HashSet<string> AudioExtensions = [".mp3", ".m4a", ".wav", ".flac", ".opus", ".aac", ".ogg"];

    private readonly ISettingsService _settingsService;
    private readonly ILogger<FileManagementService> _logger;

    public FileManagementService(ISettingsService settingsService, ILogger<FileManagementService> logger)
    {
        _settingsService = settingsService;
        _logger = logger;
    }

    public bool HasSufficientDiskSpace(string directoryPath, long requiredBytes, out long availableBytes)
    {
        availableBytes = 0;
        if (requiredBytes <= 0)
        {
            return true;
        }

        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(directoryPath));
            if (string.IsNullOrWhiteSpace(root))
            {
                return true;
            }

            var drive = new DriveInfo(root);
            availableBytes = drive.AvailableFreeSpace;
            // Require requested size plus a 50 MB safety buffer
            return availableBytes >= requiredBytes + (50L * 1024 * 1024);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to inspect free disk space for {Directory}", directoryPath);
            return true;
        }
    }

    public bool TryEnsureDirectoryWritable(string directoryPath, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            errorMessage = "Output directory path cannot be empty.";
            return false;
        }

        try
        {
            Directory.CreateDirectory(directoryPath);
            var probeFile = Path.Combine(directoryPath, $".youdm_write_probe_{Guid.NewGuid():N}.tmp");
            using (File.Create(probeFile, 1, FileOptions.DeleteOnClose))
            {
            }

            errorMessage = null;
            return true;
        }
        catch (UnauthorizedAccessException ex)
        {
            errorMessage = $"No write permission in '{directoryPath}': {ex.Message}";
            return false;
        }
        catch (Exception ex)
        {
            errorMessage = $"Cannot write to output directory '{directoryPath}': {ex.Message}";
            return false;
        }
    }

    public bool ShouldSkipExisting(DownloadTaskItem task, string extension, out string existingPath)
    {
        var effectiveMode = GetEffectiveDuplicateHandling(task.Options);
        var (targetDir, baseName) = ResolveTargetDirectoryAndFileName(task);
        var ext = extension.StartsWith('.') ? extension : $".{extension}";
        existingPath = Path.Combine(targetDir, $"{baseName}{ext}");

        return effectiveMode == DuplicateHandlingMode.Skip &&
               File.Exists(existingPath) &&
               new FileInfo(existingPath).Length > 0;
    }

    public string PrepareOutputPath(DownloadTaskItem task, string extension)
    {
        var (targetDir, fileName) = ResolveTargetDirectoryAndFileName(task);
        Directory.CreateDirectory(targetDir);

        var effectiveMode = GetEffectiveDuplicateHandling(task.Options);
        return FileNameHelper.ResolveOutputPath(targetDir, fileName, extension, effectiveMode);
    }

    private (string TargetDir, string FileName) ResolveTargetDirectoryAndFileName(DownloadTaskItem task)
    {
        var baseDir = string.IsNullOrWhiteSpace(task.Options.OutputDirectory)
            ? _settingsService.Current.DefaultDownloadDirectory
            : task.Options.OutputDirectory;

        var targetDir = !string.IsNullOrWhiteSpace(task.Options.PlaylistTitle)
            ? Path.Combine(baseDir, FileNameHelper.SanitizeFileName(task.Options.PlaylistTitle, "Playlist"))
            : baseDir;

        var fileName = FileNameHelper.BuildFileName(
            task.Options.FileNameTemplate,
            task.Title,
            task.ChannelName,
            task.VideoId,
            task.QualityLabel,
            task.FormatLabel,
            task.Options.PlaylistIndex,
            task.Options.PreservePlaylistOrder,
            task.Options.PlaylistTitle,
            task.Description,
            task.UploadDate);

        return (targetDir, fileName);
    }

    private static DuplicateHandlingMode GetEffectiveDuplicateHandling(DownloadOptions options)
    {
        if (!options.AvoidDuplicates && options.DuplicateHandling == DuplicateHandlingMode.Rename)
        {
            return DuplicateHandlingMode.Overwrite;
        }

        return options.DuplicateHandling;
    }

    public string GetTempWorkingDirectory()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var path = Path.Combine(appData, "YouDM", "YouTubeDownloader", "Temp");
        Directory.CreateDirectory(path);
        return path;
    }

    public IReadOnlyList<LibraryItem> ScanLibrary(string rootDirectory, IReadOnlyList<DownloadHistoryEntry> history)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory) || !Directory.Exists(rootDirectory))
        {
            return Array.Empty<LibraryItem>();
        }

        var historyLookup = history
            .Where(h => !string.IsNullOrWhiteSpace(h.OutputFilePath))
            .GroupBy(h => h.OutputFilePath!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var items = new List<LibraryItem>();
        IEnumerable<string> files;

        try
        {
            files = Directory.EnumerateFiles(rootDirectory, "*.*", SearchOption.AllDirectories);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to enumerate media library directory {Root}", rootDirectory);
            return Array.Empty<LibraryItem>();
        }

        foreach (var file in files)
        {
            var ext = Path.GetExtension(file).ToLowerInvariant();
            if (!VideoExtensions.Contains(ext) && !AudioExtensions.Contains(ext))
            {
                continue;
            }

            try
            {
                var info = new FileInfo(file);
                var dirName = Path.GetDirectoryName(file);
                var isInsidePlaylistSubfolder = !string.IsNullOrWhiteSpace(dirName) &&
                    !Path.GetFullPath(dirName).TrimEnd(Path.DirectorySeparatorChar)
                        .Equals(Path.GetFullPath(rootDirectory).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);

                historyLookup.TryGetValue(file, out var match);

                var category = isInsidePlaylistSubfolder
                    ? LibraryCategory.Playlists
                    : AudioExtensions.Contains(ext)
                        ? LibraryCategory.Audio
                        : LibraryCategory.Videos;

                items.Add(new LibraryItem
                {
                    FilePath = file,
                    FileName = info.Name,
                    Title = match?.Title ?? Path.GetFileNameWithoutExtension(info.Name),
                    ChannelName = match?.ChannelName ?? string.Empty,
                    Format = ext.TrimStart('.').ToUpperInvariant(),
                    FileSizeBytes = info.Length,
                    Duration = match?.Duration,
                    DownloadedAt = info.CreationTimeUtc,
                    Category = category,
                    PlaylistFolder = isInsidePlaylistSubfolder ? Path.GetFileName(dirName) : null,
                    ThumbnailUrl = match?.ThumbnailUrl
                });
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Skipping unreadable file {File}", file);
            }
        }

        return items.OrderByDescending(i => i.DownloadedAt).ToList();
    }

    public bool TryOpenFile(string filePath, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            errorMessage = "The file no longer exists on disk.";
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            errorMessage = null;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = $"Unable to open file: {ex.Message}";
            return false;
        }
    }

    public bool TryOpenFolderAndSelect(string filePath, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            errorMessage = "No file path available.";
            return false;
        }

        try
        {
            if (File.Exists(filePath))
            {
                Process.Start("explorer.exe", $"/select,\"{filePath}\"");
                errorMessage = null;
                return true;
            }

            var folder = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
            {
                Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
                errorMessage = null;
                return true;
            }

            errorMessage = "Containing folder does not exist.";
            return false;
        }
        catch (Exception ex)
        {
            errorMessage = $"Unable to open folder: {ex.Message}";
            return false;
        }
    }

    public bool TryOpenDirectory(string directoryPath, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
        {
            errorMessage = "Directory does not exist.";
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo(directoryPath) { UseShellExecute = true });
            errorMessage = null;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = $"Unable to open directory: {ex.Message}";
            return false;
        }
    }

    public bool TryDeleteFile(string filePath, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            errorMessage = "File not found.";
            return false;
        }

        try
        {
            File.Delete(filePath);
            errorMessage = null;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = $"Could not delete file: {ex.Message}";
            return false;
        }
    }
}
