using System.IO;
using System.Text.RegularExpressions;
using YouTubeDownloader.Models;

namespace YouTubeDownloader.Helpers;

public static partial class FileNameHelper
{
    private static readonly char[] ExtraInvalidChars = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"^\s*[-–—·]+\s*|\s*[-–—·]+\s*$", RegexOptions.Compiled)]
    private static partial Regex EdgeSeparatorRegex();

    [GeneratedRegex(@"\s+[-–—]\s+[-–—]\s+", RegexOptions.Compiled)]
    private static partial Regex DoubleDashRegex();

    public static string SanitizeFileName(string input, string fallback = "download")
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return fallback;
        }

        var invalid = Path.GetInvalidFileNameChars().Concat(ExtraInvalidChars).Distinct().ToHashSet();
        var chars = input.Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        var cleaned = MultiSpaceRegex().Replace(new string(chars), " ").Trim().TrimEnd('.');

        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return fallback;
        }

        // Prevent overly long Windows path segments
        return cleaned.Length > 150 ? cleaned[..150].Trim() : cleaned;
    }

    public static string BuildFileName(
        string template,
        string title,
        string channelName,
        string videoId,
        string quality,
        string format,
        int? playlistIndex,
        bool preservePlaylistOrdering)
    {
        return BuildFileName(
            template,
            title,
            channelName,
            videoId,
            quality,
            format,
            playlistIndex,
            preservePlaylistOrdering,
            playlistTitle: null,
            description: null,
            uploadDate: null);
    }

    public static string BuildFileName(
        string template,
        string title,
        string channelName,
        string videoId,
        string quality,
        string format,
        int? playlistIndex,
        bool preservePlaylistOrdering,
        string? playlistTitle,
        string? description = null,
        DateTimeOffset? uploadDate = null)
    {
        var effectiveTemplate = string.IsNullOrWhiteSpace(template) ? "{title}" : template.Trim();
        var music = SmartMusicMetadataParser.Parse(title, channelName, description, uploadDate, playlistTitle);

        var indexPrefix = playlistIndex.HasValue ? playlistIndex.Value.ToString("D3") : string.Empty;
        var expanded = effectiveTemplate
            .Replace("{title}", title, StringComparison.OrdinalIgnoreCase)
            .Replace("{songtitle}", music.SongTitle, StringComparison.OrdinalIgnoreCase)
            .Replace("{artist}", music.Artist, StringComparison.OrdinalIgnoreCase)
            .Replace("{channel}", channelName, StringComparison.OrdinalIgnoreCase)
            .Replace("{playlist}", playlistTitle ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{genre}", music.Genre, StringComparison.OrdinalIgnoreCase)
            .Replace("{year}", music.Year > 0 ? music.Year.ToString() : string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{id}", videoId, StringComparison.OrdinalIgnoreCase)
            .Replace("{quality}", quality, StringComparison.OrdinalIgnoreCase)
            .Replace("{format}", format, StringComparison.OrdinalIgnoreCase)
            .Replace("{index}", indexPrefix, StringComparison.OrdinalIgnoreCase)
            .Replace("{date}", DateTime.Now.ToString("yyyy-MM-dd"), StringComparison.OrdinalIgnoreCase);

        if (preservePlaylistOrdering &&
            playlistIndex.HasValue &&
            !effectiveTemplate.Contains("{index}", StringComparison.OrdinalIgnoreCase))
        {
            expanded = $"{indexPrefix} - {expanded}";
        }

        // Collapse orphaned separators caused by empty tokens (e.g. missing {index}, {playlist}, or {genre})
        expanded = DoubleDashRegex().Replace(expanded, " - ");
        expanded = EdgeSeparatorRegex().Replace(expanded, string.Empty);

        return SanitizeFileName(expanded, SanitizeFileName(title, videoId));
    }

    public static string ResolveUniquePath(string directory, string baseFileName, string extension, bool avoidDuplicates)
    {
        return ResolveOutputPath(
            directory,
            baseFileName,
            extension,
            avoidDuplicates ? DuplicateHandlingMode.Rename : DuplicateHandlingMode.Overwrite);
    }

    public static string ResolveOutputPath(string directory, string baseFileName, string extension, DuplicateHandlingMode duplicateHandling)
    {
        var ext = extension.StartsWith('.') ? extension : $".{extension}";
        var candidate = Path.Combine(directory, $"{baseFileName}{ext}");

        if (duplicateHandling is DuplicateHandlingMode.Overwrite or DuplicateHandlingMode.Skip || !File.Exists(candidate))
        {
            return candidate;
        }

        var counter = 1;
        while (true)
        {
            var numbered = Path.Combine(directory, $"{baseFileName} ({counter}){ext}");
            if (!File.Exists(numbered))
            {
                return numbered;
            }
            counter++;
        }
    }
}
