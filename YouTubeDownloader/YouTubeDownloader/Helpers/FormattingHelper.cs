namespace YouTubeDownloader.Helpers;

public static class FormattingHelper
{
    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0)
        {
            return "0 B";
        }

        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var index = 0;
        while (value >= 1024 && index < units.Length - 1)
        {
            value /= 1024;
            index++;
        }

        return index == 0 ? $"{value:0} {units[index]}" : $"{value:0.0} {units[index]}";
    }

    public static string FormatSpeed(double bytesPerSecond)
    {
        if (bytesPerSecond <= 0)
        {
            return "--";
        }

        return $"{FormatBytes((long)bytesPerSecond)}/s";
    }

    public static string FormatDuration(TimeSpan? duration)
    {
        if (!duration.HasValue || duration.Value <= TimeSpan.Zero)
        {
            return "--:--";
        }

        var ts = duration.Value;
        return ts.TotalHours >= 1
            ? ts.ToString(@"h\:mm\:ss")
            : ts.ToString(@"m\:ss");
    }

    public static string FormatEta(TimeSpan? eta)
    {
        if (!eta.HasValue || eta.Value <= TimeSpan.Zero)
        {
            return "--";
        }

        var ts = eta.Value;
        if (ts.TotalHours >= 1)
        {
            return $"{(int)ts.TotalHours}h {ts.Minutes}m";
        }

        if (ts.TotalMinutes >= 1)
        {
            return $"{ts.Minutes}m {ts.Seconds}s";
        }

        return $"{Math.Max(1, ts.Seconds)}s";
    }
}
