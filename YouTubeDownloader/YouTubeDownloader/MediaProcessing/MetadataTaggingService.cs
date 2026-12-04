using System.IO;
using Microsoft.Extensions.Logging;
using TagLib;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;
using File = System.IO.File;

namespace YouTubeDownloader.MediaProcessing;

public sealed class MetadataTaggingService : IMetadataTaggingService
{
    private readonly ILogger<MetadataTaggingService> _logger;

    public MetadataTaggingService(ILogger<MetadataTaggingService> logger)
    {
        _logger = logger;
    }

    public Task EmbedTagsAsync(
        string filePath,
        DownloadTaskItem task,
        byte[]? thumbnailBytes,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            return Task.CompletedTask;
        }

        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext is ".wav" or ".webm")
        {
            // WAV/WebM containers have limited or unsupported ID3/MP4 cover tagging in TagLibSharp
            return Task.CompletedTask;
        }

        return Task.Run(() =>
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var tagFile = TagLib.File.Create(filePath);

                if (task.Options.EmbedMetadata)
                {
                    tagFile.Tag.Title = task.Title;
                    tagFile.Tag.Performers = [task.ChannelName];
                    tagFile.Tag.AlbumArtists = [task.ChannelName];
                    if (!string.IsNullOrWhiteSpace(task.Options.PlaylistTitle))
                    {
                        tagFile.Tag.Album = task.Options.PlaylistTitle;
                    }

                    if (task.Options.PlaylistIndex.HasValue)
                    {
                        tagFile.Tag.Track = (uint)task.Options.PlaylistIndex.Value;
                    }

                    tagFile.Tag.Comment = $"Downloaded from {task.SourceUrl}";
                }

                if (task.Options.EmbedThumbnail && thumbnailBytes is { Length: > 0 } && ext is ".mp3" or ".m4a" or ".flac" or ".mp4")
                {
                    var picture = new Picture(new ByteVector(thumbnailBytes))
                    {
                        Type = PictureType.FrontCover,
                        Description = "Thumbnail",
                        MimeType = "image/jpeg"
                    };
                    tagFile.Tag.Pictures = [picture];
                }

                tagFile.Save();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not embed metadata tags into {FilePath}", filePath);
            }
        }, cancellationToken);
    }
}
