using Xunit;
using YouTubeDownloader.Helpers;
using YouTubeDownloader.Models;

namespace YouTubeDownloader.Tests;

public sealed class YouTubeUrlParserTests
{
    [Theory]
    [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://youtu.be/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    [InlineData("https://m.youtube.com/watch?v=dQw4w9WgXcQ&t=42s", "dQw4w9WgXcQ")]
    [InlineData("dQw4w9WgXcQ", "dQw4w9WgXcQ")]
    public void Parse_ValidVideoUrls_ReturnsVideoType(string url, string expectedVideoId)
    {
        var parsed = YouTubeUrlParser.Parse(url);

        Assert.Equal(YouTubeUrlType.Video, parsed.UrlType);
        Assert.Equal(expectedVideoId, parsed.VideoId);
    }

    [Fact]
    public void Parse_PlaylistUrl_ReturnsPlaylistType()
    {
        var parsed = YouTubeUrlParser.Parse("https://www.youtube.com/playlist?list=PLrAXtmErZgOeiKm4sgNOknGvNjby9efdf");

        Assert.Equal(YouTubeUrlType.Playlist, parsed.UrlType);
        Assert.Equal("PLrAXtmErZgOeiKm4sgNOknGvNjby9efdf", parsed.PlaylistId);
    }

    [Theory]
    [InlineData("https://www.youtube.com/@BlenderOfficial", ChannelIdentifierKind.Handle, "BlenderOfficial")]
    [InlineData("https://www.youtube.com/channel/UC_x5XG1OV2P6uZZ5FSM9Ttw", ChannelIdentifierKind.ChannelId, "UC_x5XG1OV2P6uZZ5FSM9Ttw")]
    [InlineData("https://www.youtube.com/c/DotNet", ChannelIdentifierKind.CustomSlug, "DotNet")]
    [InlineData("https://www.youtube.com/user/Google", ChannelIdentifierKind.UserName, "Google")]
    public void Parse_ChannelUrls_ReturnsChannelType(string url, ChannelIdentifierKind kind, string identifier)
    {
        var parsed = YouTubeUrlParser.Parse(url);

        Assert.Equal(YouTubeUrlType.Channel, parsed.UrlType);
        Assert.Equal(kind, parsed.ChannelKind);
        Assert.Equal(identifier, parsed.ChannelIdentifier);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("https://vimeo.com/123456")]
    [InlineData("not a valid url at all")]
    public void Parse_UnsupportedOrInvalidUrls_ReturnsUnknown(string url)
    {
        var parsed = YouTubeUrlParser.Parse(url);

        Assert.Equal(YouTubeUrlType.Unknown, parsed.UrlType);
    }

    [Fact]
    public void ParseMany_ExtractsUniqueValidUrls_AndSeparatesInvalidTokens()
    {
        var input = """
            https://www.youtube.com/watch?v=dQw4w9WgXcQ
            https://youtu.be/dQw4w9WgXcQ
            https://www.youtube.com/playlist?list=PLrAXtmErZgOeiKm4sgNOknGvNjby9efdf
            https://www.youtube.com/@BlenderOfficial
            https://vimeo.com/999999
            """;

        var result = YouTubeUrlParser.ParseMany(input);

        Assert.Equal(3, result.ValidUrls.Count);
        Assert.Equal(YouTubeUrlType.Video, result.ValidUrls[0].UrlType);
        Assert.Equal(YouTubeUrlType.Playlist, result.ValidUrls[1].UrlType);
        Assert.Equal(YouTubeUrlType.Channel, result.ValidUrls[2].UrlType);
        Assert.Single(result.InvalidTokens);
    }
}
