using System.Text.RegularExpressions;
using YouTubeDownloader.Models;

namespace YouTubeDownloader.Helpers;

public sealed class ParsedYouTubeUrl
{
    public YouTubeUrlType UrlType { get; init; }
    public string NormalizedUrl { get; init; } = string.Empty;
    public string? VideoId { get; init; }
    public string? PlaylistId { get; init; }
    public string? ChannelIdentifier { get; init; }
    public ChannelIdentifierKind ChannelKind { get; init; }
}

public enum ChannelIdentifierKind
{
    None,
    ChannelId,
    Handle,
    CustomSlug,
    UserName
}

public static partial class YouTubeUrlParser
{
    [GeneratedRegex(@"^[a-zA-Z0-9_-]{11}$", RegexOptions.Compiled)]
    private static partial Regex VideoIdRegex();

    [GeneratedRegex(@"^[a-zA-Z0-9_-]{10,}$", RegexOptions.Compiled)]
    private static partial Regex PlaylistIdRegex();

    [GeneratedRegex(@"^UC[a-zA-Z0-9_-]{22}$", RegexOptions.Compiled)]
    private static partial Regex ChannelIdRegex();

    public sealed record BulkUrlParseResult(
        IReadOnlyList<ParsedYouTubeUrl> ValidUrls,
        IReadOnlyList<string> InvalidTokens);

    public static BulkUrlParseResult ParseMany(string? rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return new BulkUrlParseResult(Array.Empty<ParsedYouTubeUrl>(), Array.Empty<string>());
        }

        var tokens = rawInput.Split(['\r', '\n', ',', ';', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var valid = new List<ParsedYouTubeUrl>();
        var invalid = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var token in tokens)
        {
            var parsed = Parse(token);
            if (parsed.UrlType == YouTubeUrlType.Unknown)
            {
                invalid.Add(token);
                continue;
            }

            if (seen.Add(parsed.NormalizedUrl))
            {
                valid.Add(parsed);
            }
        }

        return new BulkUrlParseResult(valid, invalid);
    }

    public static ParsedYouTubeUrl Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return new ParsedYouTubeUrl { UrlType = YouTubeUrlType.Unknown };
        }

        var trimmed = input.Trim();
        if (!trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (VideoIdRegex().IsMatch(trimmed))
            {
                return new ParsedYouTubeUrl
                {
                    UrlType = YouTubeUrlType.Video,
                    VideoId = trimmed,
                    NormalizedUrl = $"https://www.youtube.com/watch?v={trimmed}"
                };
            }

            if (ChannelIdRegex().IsMatch(trimmed))
            {
                return new ParsedYouTubeUrl
                {
                    UrlType = YouTubeUrlType.Channel,
                    ChannelIdentifier = trimmed,
                    ChannelKind = ChannelIdentifierKind.ChannelId,
                    NormalizedUrl = $"https://www.youtube.com/channel/{trimmed}"
                };
            }

            trimmed = $"https://{trimmed}";
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            return new ParsedYouTubeUrl { UrlType = YouTubeUrlType.Unknown };
        }

        var host = uri.Host.ToLowerInvariant();
        if (host is not ("youtube.com" or "www.youtube.com" or "m.youtube.com" or "music.youtube.com" or "youtu.be"))
        {
            return new ParsedYouTubeUrl { UrlType = YouTubeUrlType.Unknown };
        }

        var query = ParseQuery(uri.Query);
        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);

        // youtu.be/<videoId>
        if (host == "youtu.be" && segments.Length >= 1 && VideoIdRegex().IsMatch(segments[0]))
        {
            query.TryGetValue("list", out var shortListId);
            if (!string.IsNullOrWhiteSpace(shortListId) && PlaylistIdRegex().IsMatch(shortListId))
            {
                return new ParsedYouTubeUrl
                {
                    UrlType = YouTubeUrlType.Playlist,
                    VideoId = segments[0],
                    PlaylistId = shortListId,
                    NormalizedUrl = $"https://www.youtube.com/playlist?list={shortListId}"
                };
            }

            return new ParsedYouTubeUrl
            {
                UrlType = YouTubeUrlType.Video,
                VideoId = segments[0],
                NormalizedUrl = $"https://www.youtube.com/watch?v={segments[0]}"
            };
        }

        // /playlist?list=...
        if (segments.Length >= 1 && segments[0].Equals("playlist", StringComparison.OrdinalIgnoreCase) &&
            query.TryGetValue("list", out var listId) && PlaylistIdRegex().IsMatch(listId))
        {
            return new ParsedYouTubeUrl
            {
                UrlType = YouTubeUrlType.Playlist,
                PlaylistId = listId,
                NormalizedUrl = $"https://www.youtube.com/playlist?list={listId}"
            };
        }

        // /watch?v=...&list=...
        if (query.TryGetValue("v", out var videoId) && VideoIdRegex().IsMatch(videoId))
        {
            // If a watch URL includes a non-radio playlist list parameter, prefer Video unless it's explicitly a playlist URL,
            // or expose PlaylistId so caller knows. Wait: standard user expectation for /watch?v=X&list=PL... is either Video or Playlist.
            // If user pastes /playlist?list=..., it's Playlist. If /watch?v=...&list=PL..., let's keep VideoId + PlaylistId,
            // defaulting UrlType to Video unless no v= is present.
            query.TryGetValue("list", out var attachedList);
            return new ParsedYouTubeUrl
            {
                UrlType = YouTubeUrlType.Video,
                VideoId = videoId,
                PlaylistId = !string.IsNullOrWhiteSpace(attachedList) && PlaylistIdRegex().IsMatch(attachedList) ? attachedList : null,
                NormalizedUrl = $"https://www.youtube.com/watch?v={videoId}"
            };
        }

        // /shorts/<id> or /live/<id> or /embed/<id>
        if (segments.Length >= 2 &&
            (segments[0].Equals("shorts", StringComparison.OrdinalIgnoreCase) ||
             segments[0].Equals("live", StringComparison.OrdinalIgnoreCase) ||
             segments[0].Equals("embed", StringComparison.OrdinalIgnoreCase)) &&
            VideoIdRegex().IsMatch(segments[1]))
        {
            return new ParsedYouTubeUrl
            {
                UrlType = YouTubeUrlType.Video,
                VideoId = segments[1],
                NormalizedUrl = $"https://www.youtube.com/watch?v={segments[1]}"
            };
        }

        // Channel URLs: /@handle, /channel/UC..., /c/slug, /user/name
        if (segments.Length >= 1 && segments[0].StartsWith('@') && segments[0].Length > 1)
        {
            var handle = segments[0][1..];
            return new ParsedYouTubeUrl
            {
                UrlType = YouTubeUrlType.Channel,
                ChannelIdentifier = handle,
                ChannelKind = ChannelIdentifierKind.Handle,
                NormalizedUrl = $"https://www.youtube.com/@{handle}"
            };
        }

        if (segments.Length >= 2)
        {
            if (segments[0].Equals("channel", StringComparison.OrdinalIgnoreCase) && ChannelIdRegex().IsMatch(segments[1]))
            {
                return new ParsedYouTubeUrl
                {
                    UrlType = YouTubeUrlType.Channel,
                    ChannelIdentifier = segments[1],
                    ChannelKind = ChannelIdentifierKind.ChannelId,
                    NormalizedUrl = $"https://www.youtube.com/channel/{segments[1]}"
                };
            }

            if (segments[0].Equals("c", StringComparison.OrdinalIgnoreCase))
            {
                return new ParsedYouTubeUrl
                {
                    UrlType = YouTubeUrlType.Channel,
                    ChannelIdentifier = segments[1],
                    ChannelKind = ChannelIdentifierKind.CustomSlug,
                    NormalizedUrl = $"https://www.youtube.com/c/{segments[1]}"
                };
            }

            if (segments[0].Equals("user", StringComparison.OrdinalIgnoreCase))
            {
                return new ParsedYouTubeUrl
                {
                    UrlType = YouTubeUrlType.Channel,
                    ChannelIdentifier = segments[1],
                    ChannelKind = ChannelIdentifierKind.UserName,
                    NormalizedUrl = $"https://www.youtube.com/user/{segments[1]}"
                };
            }
        }

        return new ParsedYouTubeUrl { UrlType = YouTubeUrlType.Unknown };
    }

    private static Dictionary<string, string> ParseQuery(string queryString)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(queryString))
        {
            return result;
        }

        var span = queryString.AsSpan();
        if (span[0] == '?')
        {
            span = span[1..];
        }

        foreach (var part in span.ToString().Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = part.IndexOf('=');
            if (idx <= 0)
            {
                continue;
            }

            var key = Uri.UnescapeDataString(part[..idx]);
            var val = Uri.UnescapeDataString(part[(idx + 1)..]);
            result[key] = val;
        }

        return result;
    }
}
