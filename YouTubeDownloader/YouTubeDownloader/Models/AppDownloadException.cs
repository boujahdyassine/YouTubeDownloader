using YouTubeDownloader.Models;

namespace YouTubeDownloader.Models;

public sealed class AppDownloadException : Exception
{
    public ErrorCategory Category { get; }

    public AppDownloadException(ErrorCategory category, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Category = category;
    }
}
