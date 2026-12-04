using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using YoutubeExplode;
using YoutubeExplode.Exceptions;
using YoutubeExplode.Videos;
using YoutubeExplode.Videos.Streams;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.DownloadEngine;

public sealed class YouTubeDownloadEngine : IDownloadEngine
{
    private readonly HttpClient _httpClient;
    private readonly YoutubeClient _youtube;
    private readonly IMediaProcessor _mediaProcessor;
    private readonly IMetadataTaggingService _taggingService;
    private readonly IFileManagementService _fileManagement;
    private readonly ISettingsService _settingsService;
    private readonly ILogger<YouTubeDownloadEngine> _logger;

    public YouTubeDownloadEngine(
        HttpClient httpClient,
        IMediaProcessor mediaProcessor,
        IMetadataTaggingService taggingService,
        IFileManagementService fileManagement,
        ISettingsService settingsService,
        ILogger<YouTubeDownloadEngine> logger)
    {
        _httpClient = httpClient;
        _youtube = new YoutubeClient(httpClient);
        _mediaProcessor = mediaProcessor;
        _taggingService = taggingService;
        _fileManagement = fileManagement;
        _settingsService = settingsService;
        _logger = logger;
    }

    public async Task ExecuteDownloadAsync(
        DownloadTaskItem task,
        IProgress<DownloadProgressUpdate> progress,
        CancellationToken cancellationToken)
    {
        var tempFiles = new List<string>();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            progress.Report(new DownloadProgressUpdate(
                DownloadStatus.FetchingStreams, 0, 0, 0, 0, null, "Fetching media streams..."));

            var videoId = !string.IsNullOrWhiteSpace(task.VideoId)
                ? task.VideoId
                : Helpers.YouTubeUrlParser.Parse(task.SourceUrl).VideoId
                  ?? throw new AppDownloadException(ErrorCategory.InvalidUrl, "Invalid YouTube video URL.");

            var manifest = await _youtube.Videos.Streams.GetManifestAsync(videoId, cancellationToken);

            var extension = task.Options.Mode == MediaMode.Video
                ? task.Options.VideoFormat.ToString().ToLowerInvariant()
                : task.Options.AudioFormat.ToString().ToLowerInvariant();

            var finalOutputPath = _fileManagement.PrepareOutputPath(task, extension);
            var outputDirectory = Path.GetDirectoryName(finalOutputPath)!;
            Directory.CreateDirectory(outputDirectory);

            var workDir = Path.Combine(_fileManagement.GetTempWorkingDirectory(), task.Id.ToString("N"));
            Directory.CreateDirectory(workDir);

            // Download thumbnail bytes if needed for embedding
            byte[]? thumbnailBytes = null;
            if ((task.Options.EmbedThumbnail || task.Options.EmbedMetadata) &&
                !string.IsNullOrWhiteSpace(task.ThumbnailUrl))
            {
                thumbnailBytes = await TryDownloadBytesAsync(task.ThumbnailUrl, cancellationToken);
            }

            // Download subtitles if requested
            string? subtitlePath = null;
            if (task.Options.DownloadSubtitles)
            {
                subtitlePath = await TryDownloadSubtitleAsync(
                    videoId, workDir, task.Options.SubtitleLanguageCode, finalOutputPath, cancellationToken);
                if (subtitlePath != null && subtitlePath.StartsWith(workDir, StringComparison.OrdinalIgnoreCase))
                {
                    tempFiles.Add(subtitlePath);
                }
            }

            if (task.Options.Mode == MediaMode.Audio)
            {
                await ExecuteAudioDownloadAsync(
                    task, manifest, workDir, finalOutputPath, tempFiles, progress, cancellationToken);
            }
            else
            {
                await ExecuteVideoDownloadAsync(
                    task, manifest, workDir, finalOutputPath, subtitlePath, tempFiles, progress, cancellationToken);
            }

            if (task.Options.EmbedMetadata || task.Options.EmbedThumbnail)
            {
                progress.Report(new DownloadProgressUpdate(
                    DownloadStatus.Tagging, 98, task.TotalBytes, task.TotalBytes, 0, null, "Embedding metadata..."));

                await _taggingService.EmbedTagsAsync(finalOutputPath, task, thumbnailBytes, cancellationToken);
            }

            task.OutputFilePath = finalOutputPath;
            var fileSize = File.Exists(finalOutputPath) ? new FileInfo(finalOutputPath).Length : task.TotalBytes;

            progress.Report(new DownloadProgressUpdate(
                DownloadStatus.Completed, 100, fileSize, fileSize, 0, TimeSpan.Zero, "Completed"));
        }
        catch (AppDownloadException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw new AppDownloadException(ErrorCategory.Cancelled, "Download was cancelled or paused.");
        }
        catch (VideoUnavailableException ex)
        {
            throw new AppDownloadException(ErrorCategory.ContentUnavailable,
                "This video is unavailable or restricted.", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new AppDownloadException(ErrorCategory.PermissionDenied,
                "Permission denied while writing to the output folder.", ex);
        }
        catch (IOException ex) when (ex.HResult == unchecked((int)0x80070070)) // ERROR_DISK_FULL
        {
            throw new AppDownloadException(ErrorCategory.InsufficientDiskSpace,
                "Not enough disk space available to complete this download.", ex);
        }
        catch (Exception ex) when (ex is HttpRequestException or SocketException or TimeoutException)
        {
            throw new AppDownloadException(ErrorCategory.NetworkFailure,
                $"Network interruption during download: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Download failed for task {TaskId} ({VideoId})", task.Id, task.VideoId);
            throw new AppDownloadException(ErrorCategory.Unknown, $"Download failed: {ex.Message}", ex);
        }
        finally
        {
            // Keep .part files only if paused so resume works; clean temporary artifacts once completed/cancelled/failed
            if (task.Status is DownloadStatus.Completed or DownloadStatus.Cancelled)
            {
                CleanupTempDirectory(task.Id);
            }
        }
    }

    private async Task ExecuteAudioDownloadAsync(
        DownloadTaskItem task,
        StreamManifest manifest,
        string workDir,
        string finalOutputPath,
        List<string> tempFiles,
        IProgress<DownloadProgressUpdate> progress,
        CancellationToken cancellationToken)
    {
        var audioStream = manifest.GetAudioOnlyStreams()
            .OrderByDescending(a => a.Bitrate.BitsPerSecond)
            .FirstOrDefault()
            ?? throw new AppDownloadException(ErrorCategory.ContentUnavailable, "No audio stream is available for this video.");

        var hasFfmpeg = await _mediaProcessor.IsFFmpegAvailableAsync(_settingsService.Current.FFmpegPath, cancellationToken);
        if (!hasFfmpeg)
        {
            throw new AppDownloadException(ErrorCategory.MissingDependency,
                "FFmpeg is required to convert audio streams. Configure FFmpeg in Settings > Advanced.");
        }

        var requiredBytes = audioStream.Size.Bytes * 2;
        if (!_fileManagement.HasSufficientDiskSpace(Path.GetDirectoryName(finalOutputPath)!, requiredBytes, out var available))
        {
            throw new AppDownloadException(ErrorCategory.InsufficientDiskSpace,
                $"Insufficient disk space. Available: {available / (1024 * 1024)} MB.");
        }

        var rawAudioPath = Path.Combine(workDir, $"audio.{audioStream.Container.Name}.part");
        tempFiles.Add(rawAudioPath);

        await DownloadStreamWithResumeAsync(
            audioStream.Url,
            rawAudioPath,
            audioStream.Size.Bytes,
            0,
            audioStream.Size.Bytes,
            0.75,
            progress,
            cancellationToken);

        progress.Report(new DownloadProgressUpdate(
            DownloadStatus.Converting, 75, audioStream.Size.Bytes, audioStream.Size.Bytes, 0, null,
            $"Converting to {task.Options.AudioFormat.ToString().ToUpperInvariant()}..."));

        var convProgress = new Progress<double>(pct =>
        {
            var mapped = 75 + (pct * 0.23);
            progress.Report(new DownloadProgressUpdate(
                DownloadStatus.Converting, mapped, audioStream.Size.Bytes, audioStream.Size.Bytes, 0, null,
                $"Converting to {task.Options.AudioFormat.ToString().ToUpperInvariant()} ({pct:0}%)..."));
        });

        await _mediaProcessor.ConvertAudioAsync(
            rawAudioPath,
            finalOutputPath,
            task.Options.AudioFormat,
            task.Options.AudioBitrate,
            task.Duration,
            convProgress,
            cancellationToken);
    }

    private async Task ExecuteVideoDownloadAsync(
        DownloadTaskItem task,
        StreamManifest manifest,
        string workDir,
        string finalOutputPath,
        string? subtitlePath,
        List<string> tempFiles,
        IProgress<DownloadProgressUpdate> progress,
        CancellationToken cancellationToken)
    {
        var videoOnly = manifest.GetVideoOnlyStreams().ToList();
        var muxed = manifest.GetMuxedStreams().ToList();
        var audioOnly = manifest.GetAudioOnlyStreams().OrderByDescending(a => a.Bitrate.BitsPerSecond).ToList();

        var selectedVideo = SelectVideoStream(videoOnly, muxed, task.Options.VideoFormat, task.Options.VideoQuality)
            ?? throw new AppDownloadException(ErrorCategory.ContentUnavailable,
                "No compatible video stream was found for the selected format and quality.");

        if (selectedVideo is MuxedStreamInfo muxedStream &&
            muxedStream.Container.Name.Equals(task.Options.VideoFormat.ToString(), StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(subtitlePath))
        {
            if (!_fileManagement.HasSufficientDiskSpace(Path.GetDirectoryName(finalOutputPath)!, muxedStream.Size.Bytes, out var avail))
            {
                throw new AppDownloadException(ErrorCategory.InsufficientDiskSpace,
                    $"Insufficient disk space. Available: {avail / (1024 * 1024)} MB.");
            }

            var partPath = Path.Combine(workDir, $"muxed.{muxedStream.Container.Name}.part");
            tempFiles.Add(partPath);

            await DownloadStreamWithResumeAsync(
                muxedStream.Url,
                partPath,
                muxedStream.Size.Bytes,
                0,
                muxedStream.Size.Bytes,
                0.96,
                progress,
                cancellationToken);

            if (File.Exists(finalOutputPath))
            {
                File.Delete(finalOutputPath);
            }
            File.Move(partPath, finalOutputPath);
            return;
        }

        // Needs FFmpeg for muxing or container remuxing/subtitles
        var hasFfmpeg = await _mediaProcessor.IsFFmpegAvailableAsync(_settingsService.Current.FFmpegPath, cancellationToken);
        if (!hasFfmpeg)
        {
            throw new AppDownloadException(ErrorCategory.MissingDependency,
                "FFmpeg is required for high-definition video muxing and format conversion. Configure FFmpeg in Settings > Advanced.");
        }

        if (selectedVideo is MuxedStreamInfo singleMuxed)
        {
            if (!_fileManagement.HasSufficientDiskSpace(Path.GetDirectoryName(finalOutputPath)!, singleMuxed.Size.Bytes * 2, out var avail))
            {
                throw new AppDownloadException(ErrorCategory.InsufficientDiskSpace,
                    $"Insufficient disk space. Available: {avail / (1024 * 1024)} MB.");
            }

            var rawPath = Path.Combine(workDir, $"video.{singleMuxed.Container.Name}.part");
            tempFiles.Add(rawPath);

            await DownloadStreamWithResumeAsync(
                singleMuxed.Url, rawPath, singleMuxed.Size.Bytes, 0, singleMuxed.Size.Bytes, 0.80, progress, cancellationToken);

            var muxProgress = new Progress<double>(pct =>
            {
                progress.Report(new DownloadProgressUpdate(
                    DownloadStatus.Converting, 80 + pct * 0.18, singleMuxed.Size.Bytes, singleMuxed.Size.Bytes, 0, null,
                    $"Packaging {task.Options.VideoFormat.ToString().ToUpperInvariant()}..."));
            });

            await _mediaProcessor.RemuxVideoAsync(
                rawPath, finalOutputPath, task.Options.VideoFormat, subtitlePath, task.Duration, muxProgress, cancellationToken);
            return;
        }

        var selectedAudio = PickBestCompatibleAudio(audioOnly, task.Options.VideoFormat)
            ?? throw new AppDownloadException(ErrorCategory.ContentUnavailable, "No compatible audio stream found.");

        var totalBytes = selectedVideo.Size.Bytes + selectedAudio.Size.Bytes;
        if (!_fileManagement.HasSufficientDiskSpace(Path.GetDirectoryName(finalOutputPath)!, totalBytes * 2, out var availableBytes))
        {
            throw new AppDownloadException(ErrorCategory.InsufficientDiskSpace,
                $"Insufficient disk space. Available: {availableBytes / (1024 * 1024)} MB.");
        }

        var videoPartPath = Path.Combine(workDir, $"video.{selectedVideo.Container.Name}.part");
        var audioPartPath = Path.Combine(workDir, $"audio.{selectedAudio.Container.Name}.part");
        tempFiles.Add(videoPartPath);
        tempFiles.Add(audioPartPath);

        await DownloadStreamWithResumeAsync(
            selectedVideo.Url,
            videoPartPath,
            selectedVideo.Size.Bytes,
            0,
            totalBytes,
            0.80,
            progress,
            cancellationToken);

        await DownloadStreamWithResumeAsync(
            selectedAudio.Url,
            audioPartPath,
            selectedAudio.Size.Bytes,
            selectedVideo.Size.Bytes,
            totalBytes,
            0.80,
            progress,
            cancellationToken);

        var mergeProgress = new Progress<double>(pct =>
        {
            progress.Report(new DownloadProgressUpdate(
                DownloadStatus.Converting, 80 + pct * 0.18, totalBytes, totalBytes, 0, null,
                $"Muxing video and audio ({pct:0}%)..."));
        });

        await _mediaProcessor.MuxStreamsAsync(
            videoPartPath,
            audioPartPath,
            finalOutputPath,
            task.Options.VideoFormat,
            subtitlePath,
            task.Duration,
            mergeProgress,
            cancellationToken);
    }

    private static IVideoStreamInfo? SelectVideoStream(
        IReadOnlyList<VideoOnlyStreamInfo> videoOnly,
        IReadOnlyList<MuxedStreamInfo> muxed,
        VideoFormat format,
        VideoQualityPreset quality)
    {
        if (quality == VideoQualityPreset.BestAvailable)
        {
            return YouTubeMetadataService.FindBestVideoStream(videoOnly, muxed, format);
        }

        if (quality == VideoQualityPreset.LowestAvailable)
        {
            return YouTubeMetadataService.FindLowestVideoStream(videoOnly, muxed, format);
        }

        var targetHeight = quality switch
        {
            VideoQualityPreset.P2160 => 2160,
            VideoQualityPreset.P1440 => 1440,
            VideoQualityPreset.P1080 => 1080,
            VideoQualityPreset.P720 => 720,
            VideoQualityPreset.P480 => 480,
            VideoQualityPreset.P360 => 360,
            _ => 1080
        };

        var exact = YouTubeMetadataService.FindMatchingVideoStream(videoOnly, muxed, format, targetHeight);
        if (exact is not null)
        {
            return exact;
        }

        // Fall back to highest stream at or below requested height
        return videoOnly.Cast<IVideoStreamInfo>()
            .Concat(muxed)
            .Where(s => s.VideoQuality.MaxHeight <= targetHeight)
            .Where(s => format == VideoFormat.Mkv ||
                        s.Container.Name.Equals(format.ToString(), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(s => s.VideoQuality.MaxHeight)
            .ThenByDescending(s => s.Bitrate.BitsPerSecond)
            .FirstOrDefault()
            ?? YouTubeMetadataService.FindBestVideoStream(videoOnly, muxed, format);
    }

    private static AudioOnlyStreamInfo? PickBestCompatibleAudio(
        IReadOnlyList<AudioOnlyStreamInfo> audioOnly,
        VideoFormat targetFormat)
    {
        if (targetFormat == VideoFormat.Mp4)
        {
            return audioOnly.FirstOrDefault(a => a.Container.Name.Equals("mp4", StringComparison.OrdinalIgnoreCase))
                ?? audioOnly.FirstOrDefault();
        }

        if (targetFormat == VideoFormat.WebM)
        {
            return audioOnly.FirstOrDefault(a => a.Container.Name.Equals("webm", StringComparison.OrdinalIgnoreCase))
                ?? audioOnly.FirstOrDefault();
        }

        return audioOnly.FirstOrDefault();
    }

    private async Task DownloadStreamWithResumeAsync(
        string streamUrl,
        string destinationPartPath,
        long streamTotalBytes,
        long priorStreamsBytes,
        long overallTotalBytes,
        double maxProgressWeight,
        IProgress<DownloadProgressUpdate> progress,
        CancellationToken cancellationToken)
    {
        var existingBytes = File.Exists(destinationPartPath) ? new FileInfo(destinationPartPath).Length : 0L;
        if (existingBytes >= streamTotalBytes && streamTotalBytes > 0)
        {
            return;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, streamUrl);
        if (existingBytes > 0)
        {
            request.Headers.Range = new RangeHeaderValue(existingBytes, null);
        }

        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            return;
        }

        response.EnsureSuccessStatusCode();

        var isResumed = existingBytes > 0 && response.StatusCode == HttpStatusCode.PartialContent;
        if (!isResumed && existingBytes > 0)
        {
            existingBytes = 0;
        }

        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var fileStream = new FileStream(
            destinationPartPath,
            isResumed ? FileMode.Append : FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        var buffer = new byte[81920];
        var currentStreamBytes = existingBytes;
        var stopwatch = Stopwatch.StartNew();
        var lastReportMs = 0L;
        var bytesSinceLastReport = 0L;
        double smoothedSpeed = 0;

        while (true)
        {
            var read = await source.ReadAsync(buffer, cancellationToken);
            if (read == 0)
            {
                break;
            }

            await fileStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            currentStreamBytes += read;
            bytesSinceLastReport += read;

            var elapsedMs = stopwatch.ElapsedMilliseconds;
            if (elapsedMs - lastReportMs >= 200)
            {
                var intervalSeconds = (elapsedMs - lastReportMs) / 1000.0;
                var instantSpeed = intervalSeconds > 0 ? bytesSinceLastReport / intervalSeconds : 0;
                smoothedSpeed = smoothedSpeed <= 0 ? instantSpeed : (smoothedSpeed * 0.6) + (instantSpeed * 0.4);

                var totalDownloaded = priorStreamsBytes + currentStreamBytes;
                var denom = Math.Max(1, overallTotalBytes);
                var pct = Math.Min(100, (double)totalDownloaded / denom * (maxProgressWeight * 100.0));

                var remainingBytes = Math.Max(0, overallTotalBytes - totalDownloaded);
                TimeSpan? eta = smoothedSpeed > 1024
                    ? TimeSpan.FromSeconds(remainingBytes / smoothedSpeed)
                    : null;

                progress.Report(new DownloadProgressUpdate(
                    DownloadStatus.Downloading,
                    pct,
                    totalDownloaded,
                    overallTotalBytes,
                    smoothedSpeed,
                    eta,
                    $"Downloading ({pct:0.0}%)"));

                lastReportMs = elapsedMs;
                bytesSinceLastReport = 0;
            }
        }
    }

    private async Task<string?> TryDownloadSubtitleAsync(
        string videoId,
        string workDir,
        string? languageCode,
        string finalOutputPath,
        CancellationToken cancellationToken)
    {
        try
        {
            var manifest = await _youtube.Videos.ClosedCaptions.GetManifestAsync(videoId, cancellationToken);
            if (manifest.Tracks.Count == 0)
            {
                return null;
            }

            var targetCode = string.IsNullOrWhiteSpace(languageCode) ? "en" : languageCode;
            var track = manifest.Tracks.FirstOrDefault(t =>
                            t.Language.Code.Equals(targetCode, StringComparison.OrdinalIgnoreCase) && !t.IsAutoGenerated)
                        ?? manifest.Tracks.FirstOrDefault(t =>
                            t.Language.Code.Equals(targetCode, StringComparison.OrdinalIgnoreCase))
                        ?? manifest.Tracks.FirstOrDefault();

            if (track is null)
            {
                return null;
            }

            var sidecarPath = Path.ChangeExtension(finalOutputPath, $".{track.Language.Code}.srt");
            await _youtube.Videos.ClosedCaptions.DownloadAsync(track, sidecarPath, cancellationToken: cancellationToken);
            return sidecarPath;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Subtitle download skipped for {VideoId}", videoId);
            return null;
        }
    }

    private async Task<byte[]?> TryDownloadBytesAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            return await _httpClient.GetByteArrayAsync(url, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not fetch thumbnail image for metadata embedding.");
            return null;
        }
    }

    private void CleanupTempDirectory(Guid taskId)
    {
        try
        {
            var dir = Path.Combine(_fileManagement.GetTempWorkingDirectory(), taskId.ToString("N"));
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Non-fatal cleanup failure for task {TaskId}", taskId);
        }
    }
}
