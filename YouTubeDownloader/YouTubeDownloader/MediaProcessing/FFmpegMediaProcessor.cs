using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.MediaProcessing;

public sealed partial class FFmpegMediaProcessor : IMediaProcessor
{
    private readonly ISettingsService _settingsService;
    private readonly ILogger<FFmpegMediaProcessor> _logger;
    private readonly object _conversionGateLock = new();
    private int _maxConcurrentConversions;
    private int _activeConversions;

    [GeneratedRegex(@"time=(\d{2}):(\d{2}):(\d{2}\.\d+)", RegexOptions.Compiled)]
    private static partial Regex FFmpegTimeRegex();

    public FFmpegMediaProcessor(ISettingsService settingsService, ILogger<FFmpegMediaProcessor> logger)
    {
        _settingsService = settingsService;
        _logger = logger;
        _maxConcurrentConversions = Math.Clamp(settingsService.Current.MaxConcurrentConversions, 1, 8);
    }

    public void ApplyConversionLimit(int maxConcurrentConversions)
    {
        lock (_conversionGateLock)
        {
            _maxConcurrentConversions = Math.Clamp(maxConcurrentConversions, 1, 8);
            Monitor.PulseAll(_conversionGateLock);
        }
    }

    public Task<string?> ResolveFFmpegPathAsync(string? configuredPath, CancellationToken cancellationToken = default)
    {
        var candidate = !string.IsNullOrWhiteSpace(configuredPath)
            ? configuredPath
            : _settingsService.Current.FFmpegPath;

        if (!string.IsNullOrWhiteSpace(candidate) && File.Exists(candidate))
        {
            return Task.FromResult<string?>(candidate);
        }

        var localAppBundled = Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
        if (File.Exists(localAppBundled))
        {
            return Task.FromResult<string?>(localAppBundled);
        }

        var toolsSubdir = Path.Combine(AppContext.BaseDirectory, "Tools", "ffmpeg.exe");
        if (File.Exists(toolsSubdir))
        {
            return Task.FromResult<string?>(toolsSubdir);
        }

        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var segment in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var probe = Path.Combine(segment.Trim(), "ffmpeg.exe");
            if (File.Exists(probe))
            {
                return Task.FromResult<string?>(probe);
            }
        }

        return Task.FromResult<string?>(null);
    }

    public async Task<bool> IsFFmpegAvailableAsync(string? configuredPath, CancellationToken cancellationToken = default)
    {
        var path = await ResolveFFmpegPathAsync(configuredPath, cancellationToken);
        return !string.IsNullOrWhiteSpace(path) && File.Exists(path);
    }

    public async Task<string> GetFFmpegVersionAsync(string? configuredPath, CancellationToken cancellationToken = default)
    {
        var path = await ResolveFFmpegPathAsync(configuredPath, cancellationToken);
        if (string.IsNullOrWhiteSpace(path))
        {
            return "Not found";
        }

        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = "-version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var line = await process.StandardOutput.ReadLineAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            return string.IsNullOrWhiteSpace(line) ? "Available" : line.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to query FFmpeg version at {Path}", path);
            return "Error probing FFmpeg";
        }
    }

    public async Task MuxStreamsAsync(
        string videoInputPath,
        string audioInputPath,
        string outputPath,
        VideoFormat targetFormat,
        string? subtitlePath,
        TimeSpan? totalDuration,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        var ffmpegPath = await EnsureFFmpegAsync(cancellationToken);
        var args = new StringBuilder();
        args.Append($"-y -i \"{videoInputPath}\" -i \"{audioInputPath}\" ");

        var embedSubs = !string.IsNullOrWhiteSpace(subtitlePath) &&
                        File.Exists(subtitlePath) &&
                        targetFormat is VideoFormat.Mp4 or VideoFormat.Mkv;

        if (embedSubs)
        {
            args.Append($"-i \"{subtitlePath}\" -map 0:v:0 -map 1:a:0 -map 2:s:0 ");
            args.Append(targetFormat == VideoFormat.Mp4 ? "-c:s mov_text " : "-c:s srt ");
        }
        else
        {
            args.Append("-map 0:v:0 -map 1:a:0 ");
        }

        args.Append(targetFormat switch
        {
            VideoFormat.WebM => "-c:v copy -c:a copy ",
            VideoFormat.Mp4 => "-c:v copy -c:a aac -b:a 192k -movflags +faststart ",
            VideoFormat.Mkv => "-c:v copy -c:a copy ",
            _ => "-c:v copy -c:a copy "
        });

        args.Append($"\"{outputPath}\"");

        await RunFFmpegAsync(ffmpegPath, args.ToString(), totalDuration, progress, cancellationToken);
    }

    public async Task RemuxVideoAsync(
        string videoInputPath,
        string outputPath,
        VideoFormat targetFormat,
        string? subtitlePath,
        TimeSpan? totalDuration,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        var ffmpegPath = await EnsureFFmpegAsync(cancellationToken);
        var args = new StringBuilder();
        args.Append($"-y -i \"{videoInputPath}\" ");

        var embedSubs = !string.IsNullOrWhiteSpace(subtitlePath) &&
                        File.Exists(subtitlePath) &&
                        targetFormat is VideoFormat.Mp4 or VideoFormat.Mkv;

        if (embedSubs)
        {
            args.Append($"-i \"{subtitlePath}\" -map 0:v:0 -map 0:a:0 -map 1:s:0 ");
            args.Append(targetFormat == VideoFormat.Mp4 ? "-c:s mov_text " : "-c:s srt ");
        }

        args.Append(targetFormat == VideoFormat.Mp4
            ? "-c:v copy -c:a copy -movflags +faststart "
            : "-c copy ");

        args.Append($"\"{outputPath}\"");
        await RunFFmpegAsync(ffmpegPath, args.ToString(), totalDuration, progress, cancellationToken);
    }

    public async Task ConvertAudioAsync(
        string audioInputPath,
        string outputPath,
        AudioFormat targetFormat,
        AudioBitratePreset targetBitrate,
        TimeSpan? totalDuration,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        var ffmpegPath = await EnsureFFmpegAsync(cancellationToken);
        var bitrateArg = targetBitrate switch
        {
            AudioBitratePreset.Kbps320 => "320k",
            AudioBitratePreset.Kbps256 => "256k",
            AudioBitratePreset.Kbps192 => "192k",
            AudioBitratePreset.Kbps128 => "128k",
            _ => "320k"
        };

        var codecArgs = targetFormat switch
        {
            AudioFormat.Mp3 => targetBitrate == AudioBitratePreset.BestAvailable
                ? "-vn -c:a libmp3lame -q:a 0"
                : $"-vn -c:a libmp3lame -b:a {bitrateArg}",
            AudioFormat.M4a or AudioFormat.Aac => targetBitrate == AudioBitratePreset.BestAvailable
                ? "-vn -c:a aac -b:a 256k"
                : $"-vn -c:a aac -b:a {bitrateArg}",
            AudioFormat.Opus => targetBitrate == AudioBitratePreset.BestAvailable
                ? "-vn -c:a libopus -b:a 192k"
                : $"-vn -c:a libopus -b:a {bitrateArg}",
            AudioFormat.Ogg => targetBitrate == AudioBitratePreset.BestAvailable
                ? "-vn -c:a libvorbis -q:a 6"
                : $"-vn -c:a libvorbis -b:a {bitrateArg}",
            AudioFormat.Wav => "-vn -c:a pcm_s16le",
            AudioFormat.Flac => "-vn -c:a flac -compression_level 5",
            _ => "-vn -c:a libmp3lame -b:a 192k"
        };

        var args = $"-y -i \"{audioInputPath}\" {codecArgs} \"{outputPath}\"";
        await RunFFmpegAsync(ffmpegPath, args, totalDuration, progress, cancellationToken);
    }

    private async Task<string> EnsureFFmpegAsync(CancellationToken cancellationToken)
    {
        var ffmpegPath = await ResolveFFmpegPathAsync(_settingsService.Current.FFmpegPath, cancellationToken);
        if (string.IsNullOrWhiteSpace(ffmpegPath))
        {
            throw new AppDownloadException(
                ErrorCategory.MissingDependency,
                "FFmpeg executable was not found. Please install FFmpeg or configure its path in Settings.");
        }

        return ffmpegPath;
    }

    private async Task AcquireConversionSlotAsync(CancellationToken cancellationToken)
    {
        await Task.Run(() =>
        {
            lock (_conversionGateLock)
            {
                while (_activeConversions >= _maxConcurrentConversions)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Monitor.Wait(_conversionGateLock, 250);
                }

                _activeConversions++;
            }
        }, cancellationToken);
    }

    private void ReleaseConversionSlot()
    {
        lock (_conversionGateLock)
        {
            if (_activeConversions > 0)
            {
                _activeConversions--;
            }

            Monitor.PulseAll(_conversionGateLock);
        }
    }

    private async Task RunFFmpegAsync(
        string ffmpegPath,
        string arguments,
        TimeSpan? totalDuration,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        await AcquireConversionSlotAsync(cancellationToken);
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = ffmpegPath,
                    Arguments = arguments,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            var errorLines = new List<string>();
            process.Start();

            var stdOutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);

            while (!process.StandardError.EndOfStream)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var line = await process.StandardError.ReadLineAsync(cancellationToken);
                if (line is null)
                {
                    break;
                }

                errorLines.Add(line);
                if (errorLines.Count > 30)
                {
                    errorLines.RemoveAt(0);
                }

                if (totalDuration.HasValue && totalDuration.Value.TotalSeconds > 0 && progress is not null)
                {
                    var match = FFmpegTimeRegex().Match(line);
                    if (match.Success &&
                        int.TryParse(match.Groups[1].Value, out var h) &&
                        int.TryParse(match.Groups[2].Value, out var m) &&
                        double.TryParse(match.Groups[3].Value, CultureInfo.InvariantCulture, out var s))
                    {
                        var current = new TimeSpan(0, h, m).Add(TimeSpan.FromSeconds(s));
                        var pct = Math.Clamp(current.TotalSeconds / totalDuration.Value.TotalSeconds * 100.0, 0, 100);
                        progress.Report(pct);
                    }
                }
            }

            await stdOutTask;
            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0)
            {
                var detail = string.Join(Environment.NewLine, errorLines.TakeLast(5));
                _logger.LogError("FFmpeg exited with code {ExitCode}: {Details}", process.ExitCode, detail);
                throw new AppDownloadException(
                    ErrorCategory.ConversionFailed,
                    $"FFmpeg conversion failed (exit code {process.ExitCode}). Check logs for details.");
            }

            progress?.Report(100);
        }
        finally
        {
            ReleaseConversionSlot();
        }
    }
}
