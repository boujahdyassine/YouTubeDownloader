using System.Net.Http;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using YoutubeExplode;
using YoutubeExplode.Common;
using YoutubeExplode.Exceptions;
using YoutubeExplode.Videos.Streams;
using YouTubeDownloader.Helpers;
using YouTubeDownloader.Logging;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.DownloadEngine;

public sealed class YouTubeMetadataService : IYouTubeMetadataService
{
    private readonly YoutubeClient _youtube;
    private readonly ILogger<YouTubeMetadataService> _logger;

    public YouTubeMetadataService(HttpClient httpClient, ILogger<YouTubeMetadataService> logger)
    {
        _youtube = new YoutubeClient(httpClient);
        _logger = logger;
    }

    public async Task<AnalysisResult> AnalyzeAsync(string url, CancellationToken cancellationToken = default)
    {
        var parsed = YouTubeUrlParser.Parse(url);
        if (parsed.UrlType == YouTubeUrlType.Unknown)
        {
            if (Uri.TryCreate(url?.Trim(), UriKind.Absolute, out _))
            {
                throw new AppDownloadException(
                    ErrorCategory.UnsupportedUrl,
                    "This URL is not a supported YouTube video, playlist, or channel URL.");
            }

            throw new AppDownloadException(
                ErrorCategory.InvalidUrl,
                "Please enter a valid YouTube URL.");
        }

        _logger.LogInformation("Analyzing YouTube URL of type {UrlType}: {Url}",
            parsed.UrlType, LoggerConfigurator.SanitizeForLog(parsed.NormalizedUrl));

        try
        {
            return parsed.UrlType switch
            {
                YouTubeUrlType.Video => new AnalysisResult
                {
                    UrlType = YouTubeUrlType.Video,
                    Video = await FetchVideoMetadataAsync(parsed.VideoId!, parsed.NormalizedUrl, cancellationToken)
                },
                YouTubeUrlType.Playlist => new AnalysisResult
                {
                    UrlType = YouTubeUrlType.Playlist,
                    Playlist = await FetchPlaylistMetadataAsync(parsed.PlaylistId!, parsed.NormalizedUrl, cancellationToken)
                },
                YouTubeUrlType.Channel => new AnalysisResult
                {
                    UrlType = YouTubeUrlType.Channel,
                    Playlist = await FetchChannelUploadsAsync(parsed, cancellationToken)
                },
                _ => throw new AppDownloadException(ErrorCategory.UnsupportedUrl, "Unsupported URL format.")
            };
        }
        catch (AppDownloadException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw new AppDownloadException(ErrorCategory.Cancelled, "Analysis was cancelled.");
        }
        catch (VideoUnavailableException ex)
        {
            _logger.LogWarning(ex, "Video unavailable: {VideoId}", parsed.VideoId);
            throw new AppDownloadException(ErrorCategory.ContentUnavailable,
                "This video is unavailable, private, or has been removed.", ex);
        }
        catch (PlaylistUnavailableException ex)
        {
            _logger.LogWarning(ex, "Playlist unavailable: {PlaylistId}", parsed.PlaylistId);
            throw new AppDownloadException(ErrorCategory.ContentUnavailable,
                "This playlist is private, empty, or unavailable.", ex);
        }
        catch (RequestLimitExceededException ex)
        {
            _logger.LogWarning(ex, "Rate limit reached while contacting YouTube.");
            throw new AppDownloadException(ErrorCategory.NetworkFailure,
                "YouTube temporarily rate-limited requests. Please wait a moment and try again.", ex);
        }
        catch (Exception ex) when (ex is HttpRequestException or SocketException or TimeoutException)
        {
            _logger.LogError(ex, "Network error during URL analysis.");
            throw new AppDownloadException(ErrorCategory.NetworkFailure,
                "Network connection failed while retrieving metadata. Check your internet connection.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during metadata retrieval.");
            throw new AppDownloadException(ErrorCategory.Unknown,
                $"Unable to retrieve metadata: {ex.Message}", ex);
        }
    }

    private async Task<VideoMetadata> FetchVideoMetadataAsync(
        string videoId,
        string normalizedUrl,
        CancellationToken cancellationToken)
    {
        var video = await _youtube.Videos.GetAsync(videoId, cancellationToken);
        var manifest = await _youtube.Videos.Streams.GetManifestAsync(videoId, cancellationToken);
        var captionManifest = await _youtube.Videos.ClosedCaptions.GetManifestAsync(videoId, cancellationToken);

        var videoOptions = BuildSupportedVideoOptions(manifest);
        var audioOnlyStreams = manifest.GetAudioOnlyStreams()
            .OrderByDescending(a => a.Bitrate.BitsPerSecond)
            .ToList();

        var audioSources = audioOnlyStreams
            .Select(a => new AudioSourceOption
            {
                Codec = a.AudioCodec,
                Container = a.Container.Name,
                SourceBitrateKbps = (int)Math.Round(a.Bitrate.KiloBitsPerSecond),
                EstimatedBytes = a.Size.Bytes,
                LanguageCode = a.AudioLanguage?.Code,
                LanguageName = a.AudioLanguage?.Name,
                IsDefaultLanguage = a.IsAudioLanguageDefault == true
            })
            .ToList();

        var audioLanguages = audioOnlyStreams
            .Where(a => a.AudioLanguage.HasValue)
            .GroupBy(a => a.AudioLanguage!.Value.Code, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var first = g.First();
                return new AudioLanguageOption
                {
                    Code = first.AudioLanguage!.Value.Code,
                    Name = first.AudioLanguage.Value.Name,
                    IsDefault = g.Any(s => s.IsAudioLanguageDefault == true)
                };
            })
            .OrderByDescending(l => l.IsDefault)
            .ThenBy(l => l.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var subtitles = captionManifest.Tracks
            .Select(t => new SubtitleTrackInfo
            {
                LanguageCode = t.Language.Code,
                LanguageName = t.Language.Name,
                IsAutoGenerated = t.IsAutoGenerated
            })
            .OrderBy(t => t.IsAutoGenerated)
            .ThenBy(t => t.LanguageName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var thumb = video.Thumbnails
            .OrderByDescending(t => t.Resolution.Area)
            .FirstOrDefault()?.Url ?? $"https://i.ytimg.com/vi/{video.Id}/hqdefault.jpg";

        var fullDescription = video.Description ?? string.Empty;
        var description = string.IsNullOrWhiteSpace(fullDescription)
            ? string.Empty
            : fullDescription.Length > 340
                ? $"{fullDescription[..340].Trim()}..."
                : fullDescription;

        return new VideoMetadata
        {
            VideoId = video.Id.Value,
            Url = normalizedUrl,
            Title = video.Title,
            ChannelName = video.Author.ChannelTitle,
            ChannelId = video.Author.ChannelId.Value,
            Duration = video.Duration ?? TimeSpan.Zero,
            UploadDate = video.UploadDate,
            DescriptionPreview = description,
            FullDescription = fullDescription,
            ThumbnailUrl = thumb,
            AvailableVideoOptions = videoOptions,
            AvailableAudioSources = audioSources,
            AvailableAudioLanguages = audioLanguages,
            AvailableSubtitles = subtitles,
            HighestSourceAudioBitrateKbps = audioSources.FirstOrDefault()?.SourceBitrateKbps ?? 128
        };
    }

    private async Task<PlaylistMetadata> FetchPlaylistMetadataAsync(
        string playlistId,
        string normalizedUrl,
        CancellationToken cancellationToken)
    {
        var playlist = await _youtube.Playlists.GetAsync(playlistId, cancellationToken);
        var videos = await _youtube.Playlists.GetVideosAsync(playlistId, cancellationToken)
            .CollectAsync();

        if (videos.Count == 0)
        {
            throw new AppDownloadException(ErrorCategory.ContentUnavailable,
                "This playlist contains no publicly accessible videos.");
        }

        var entries = videos.Select((v, idx) => new PlaylistVideoEntry
        {
            Index = idx + 1,
            VideoId = v.Id.Value,
            Url = $"https://www.youtube.com/watch?v={v.Id.Value}",
            Title = v.Title,
            ChannelName = v.Author.ChannelTitle,
            Duration = v.Duration,
            ThumbnailUrl = v.Thumbnails
                .OrderByDescending(t => t.Resolution.Area)
                .FirstOrDefault()?.Url ?? $"https://i.ytimg.com/vi/{v.Id.Value}/mqdefault.jpg"
        }).ToList();

        var thumb = playlist.Thumbnails
            .OrderByDescending(t => t.Resolution.Area)
            .FirstOrDefault()?.Url ?? entries[0].ThumbnailUrl;

        return new PlaylistMetadata
        {
            Id = playlist.Id.Value,
            Url = normalizedUrl,
            Title = playlist.Title,
            ChannelName = playlist.Author?.ChannelTitle ?? entries[0].ChannelName,
            ThumbnailUrl = thumb,
            IsChannelUploadCollection = false,
            Videos = entries
        };
    }

    private async Task<PlaylistMetadata> FetchChannelUploadsAsync(
        ParsedYouTubeUrl parsed,
        CancellationToken cancellationToken)
    {
        var channel = parsed.ChannelKind switch
        {
            ChannelIdentifierKind.Handle => await _youtube.Channels.GetByHandleAsync(parsed.ChannelIdentifier!, cancellationToken),
            ChannelIdentifierKind.CustomSlug => await _youtube.Channels.GetBySlugAsync(parsed.ChannelIdentifier!, cancellationToken),
            ChannelIdentifierKind.UserName => await _youtube.Channels.GetByUserAsync(parsed.ChannelIdentifier!, cancellationToken),
            ChannelIdentifierKind.ChannelId => await _youtube.Channels.GetAsync(parsed.ChannelIdentifier!, cancellationToken),
            _ => await _youtube.Channels.GetAsync(parsed.NormalizedUrl, cancellationToken)
        };

        var uploads = await _youtube.Channels.GetUploadsAsync(channel.Id, cancellationToken)
            .CollectAsync();

        if (uploads.Count == 0)
        {
            throw new AppDownloadException(ErrorCategory.ContentUnavailable,
                "No public uploads were found for this channel.");
        }

        var entries = uploads.Select((v, idx) => new PlaylistVideoEntry
        {
            Index = idx + 1,
            VideoId = v.Id.Value,
            Url = $"https://www.youtube.com/watch?v={v.Id.Value}",
            Title = v.Title,
            ChannelName = v.Author.ChannelTitle,
            Duration = v.Duration,
            ThumbnailUrl = v.Thumbnails
                .OrderByDescending(t => t.Resolution.Area)
                .FirstOrDefault()?.Url ?? $"https://i.ytimg.com/vi/{v.Id.Value}/mqdefault.jpg"
        }).ToList();

        var thumb = channel.Thumbnails
            .OrderByDescending(t => t.Resolution.Area)
            .FirstOrDefault()?.Url ?? entries[0].ThumbnailUrl;

        return new PlaylistMetadata
        {
            Id = channel.Id.Value,
            Url = parsed.NormalizedUrl,
            Title = $"{channel.Title} - Uploads",
            ChannelName = channel.Title,
            ThumbnailUrl = thumb,
            IsChannelUploadCollection = true,
            Videos = entries
        };
    }

    private static IReadOnlyList<FormatQualityOption> BuildSupportedVideoOptions(StreamManifest manifest)
    {
        var videoOnly = manifest.GetVideoOnlyStreams().ToList();
        var muxed = manifest.GetMuxedStreams().ToList();
        var audioOnly = manifest.GetAudioOnlyStreams().OrderByDescending(a => a.Bitrate.BitsPerSecond).ToList();

        var bestAudio = audioOnly.FirstOrDefault();
        var result = new List<FormatQualityOption>();

        var qualityTiers = new (VideoQualityPreset Preset, int TargetHeight, string Label)[]
        {
            (VideoQualityPreset.P2160, 2160, "2160p (4K)"),
            (VideoQualityPreset.P1440, 1440, "1440p (2K)"),
            (VideoQualityPreset.P1080, 1080, "1080p (Full HD)"),
            (VideoQualityPreset.P720, 720, "720p (HD)"),
            (VideoQualityPreset.P480, 480, "480p"),
            (VideoQualityPreset.P360, 360, "360p")
        };

        foreach (var format in new[] { VideoFormat.Mp4, VideoFormat.Mkv, VideoFormat.WebM })
        {
            var maxHeightAvailable = videoOnly.Concat<IVideoStreamInfo>(muxed)
                .Select(s => s.VideoQuality.MaxHeight)
                .DefaultIfEmpty(0)
                .Max();

            if (maxHeightAvailable == 0)
            {
                continue;
            }

            foreach (var tier in qualityTiers)
            {
                var matchingVideo = FindMatchingVideoStream(videoOnly, muxed, format, tier.TargetHeight);
                if (matchingVideo is null)
                {
                    continue;
                }

                var requiresMuxing = matchingVideo is VideoOnlyStreamInfo;
                var estimatedAudioBytes = requiresMuxing ? bestAudio?.Size.Bytes ?? 0 : 0;

                result.Add(new FormatQualityOption
                {
                    Format = format,
                    Quality = tier.Preset,
                    Label = tier.Label,
                    MaxHeight = matchingVideo.VideoQuality.MaxHeight,
                    VideoCodec = matchingVideo.VideoCodec,
                    AudioCodec = matchingVideo is MuxedStreamInfo m ? m.AudioCodec : bestAudio?.AudioCodec ?? string.Empty,
                    EstimatedTotalBytes = matchingVideo.Size.Bytes + estimatedAudioBytes,
                    RequiresMuxing = requiresMuxing
                });
            }

            // Always add BestAvailable & LowestAvailable if format has at least one viable stream
            var bestForFormat = FindBestVideoStream(videoOnly, muxed, format);
            if (bestForFormat is not null)
            {
                var requiresMuxing = bestForFormat is VideoOnlyStreamInfo;
                result.Insert(0, new FormatQualityOption
                {
                    Format = format,
                    Quality = VideoQualityPreset.BestAvailable,
                    Label = $"Best Available ({bestForFormat.VideoQuality.MaxHeight}p)",
                    MaxHeight = bestForFormat.VideoQuality.MaxHeight,
                    VideoCodec = bestForFormat.VideoCodec,
                    AudioCodec = bestForFormat is MuxedStreamInfo m ? m.AudioCodec : bestAudio?.AudioCodec ?? string.Empty,
                    EstimatedTotalBytes = bestForFormat.Size.Bytes + (requiresMuxing ? bestAudio?.Size.Bytes ?? 0 : 0),
                    RequiresMuxing = requiresMuxing
                });

                var lowestForFormat = FindLowestVideoStream(videoOnly, muxed, format);
                if (lowestForFormat is not null)
                {
                    var lowRequiresMux = lowestForFormat is VideoOnlyStreamInfo;
                    result.Add(new FormatQualityOption
                    {
                        Format = format,
                        Quality = VideoQualityPreset.LowestAvailable,
                        Label = $"Lowest Available ({lowestForFormat.VideoQuality.MaxHeight}p)",
                        MaxHeight = lowestForFormat.VideoQuality.MaxHeight,
                        VideoCodec = lowestForFormat.VideoCodec,
                        AudioCodec = lowestForFormat is MuxedStreamInfo lm ? lm.AudioCodec : bestAudio?.AudioCodec ?? string.Empty,
                        EstimatedTotalBytes = lowestForFormat.Size.Bytes + (lowRequiresMux ? bestAudio?.Size.Bytes ?? 0 : 0),
                        RequiresMuxing = lowRequiresMux
                    });
                }
            }
        }

        return result;
    }

    public static IVideoStreamInfo? FindMatchingVideoStream(
        IReadOnlyList<VideoOnlyStreamInfo> videoOnly,
        IReadOnlyList<MuxedStreamInfo> muxed,
        VideoFormat targetFormat,
        int exactHeight,
        bool preferHighestFps = true)
    {
        var baseQuery = videoOnly.Cast<IVideoStreamInfo>()
            .Concat(muxed)
            .Where(s => s.VideoQuality.MaxHeight == exactHeight)
            .Where(s => IsCompatibleWithTargetFormat(s, targetFormat))
            .OrderByDescending(s => s is VideoOnlyStreamInfo);

        var candidates = preferHighestFps
            ? baseQuery.ThenByDescending(s => s.VideoQuality.Framerate).ThenByDescending(s => s.Bitrate.BitsPerSecond)
            : baseQuery.ThenBy(s => s.VideoQuality.Framerate > 30).ThenByDescending(s => s.Bitrate.BitsPerSecond);

        return candidates.FirstOrDefault();
    }

    public static IVideoStreamInfo? FindBestVideoStream(
        IReadOnlyList<VideoOnlyStreamInfo> videoOnly,
        IReadOnlyList<MuxedStreamInfo> muxed,
        VideoFormat targetFormat,
        bool preferHighestFps = true)
    {
        var baseQuery = videoOnly.Cast<IVideoStreamInfo>()
            .Concat(muxed)
            .Where(s => IsCompatibleWithTargetFormat(s, targetFormat))
            .OrderByDescending(s => s.VideoQuality.MaxHeight);

        var candidates = preferHighestFps
            ? baseQuery.ThenByDescending(s => s.VideoQuality.Framerate).ThenByDescending(s => s.Bitrate.BitsPerSecond)
            : baseQuery.ThenBy(s => s.VideoQuality.Framerate > 30).ThenByDescending(s => s.Bitrate.BitsPerSecond);

        return candidates.FirstOrDefault();
    }

    public static IVideoStreamInfo? FindLowestVideoStream(
        IReadOnlyList<VideoOnlyStreamInfo> videoOnly,
        IReadOnlyList<MuxedStreamInfo> muxed,
        VideoFormat targetFormat)
    {
        return videoOnly.Cast<IVideoStreamInfo>()
            .Concat(muxed)
            .Where(s => IsCompatibleWithTargetFormat(s, targetFormat))
            .OrderBy(s => s.VideoQuality.MaxHeight)
            .ThenBy(s => s.Bitrate.BitsPerSecond)
            .FirstOrDefault();
    }

    private static bool IsCompatibleWithTargetFormat(IVideoStreamInfo stream, VideoFormat format)
    {
        return format switch
        {
            VideoFormat.WebM => stream.Container.Name.Equals("webm", StringComparison.OrdinalIgnoreCase),
            VideoFormat.Mp4 => stream.Container.Name.Equals("mp4", StringComparison.OrdinalIgnoreCase),
            VideoFormat.Mkv => true, // MKV cleanly muxes any H264/VP9/AV1 stream via FFmpeg
            _ => true
        };
    }
}
