using System.IO;
using System.Text.RegularExpressions;
using YouTubeDownloader.Models;

namespace YouTubeDownloader.Helpers;

public static partial class FileNameHelper
{
    private static readonly char[] ExtraInvalidChars = ['<', '>', ':', '"', '/', '\\', '|', '?', '*'];

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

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
        var effectiveTemplate = string.IsNullOrWhiteSpace(template) ? "{title}" : template.Trim();

        var indexPrefix = playlistIndex.HasValue ? playlistIndex.Value.ToString("D3") : string.Empty;
        var expanded = effectiveTemplate
            .Replace("{title}", title, StringComparison.OrdinalIgnoreCase)
            .Replace("{channel}", channelName, StringComparison.OrdinalIgnoreCase)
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

        return SanitizeFileName(expanded, SanitizeFileName(title, videoId));
    }

    public static string ResolveUniquePath(string directory, string baseFileName, string extension, bool avoidDuplicates)
    {
        var ext = extension.StartsWith('.') ? extension : $".{extension}";
        var candidate = Path.Combine(directory, $"{baseFileName}{ext}");

        if (!avoidDuplicates || !File.Exists(candidate))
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
