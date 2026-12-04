using System.IO;
using System.Text.RegularExpressions;
using Serilog;
using Serilog.Core;

namespace YouTubeDownloader.Logging;

public static partial class LoggerConfigurator
{
    [GeneratedRegex(@"(token|cookie|auth|key|secret|password)=([^&\s]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SensitiveQueryRegex();

    public static string GetDefaultLogDirectory()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "StreamVault", "YouTubeDownloader", "Logs");
    }

    public static Logger CreateLogger(string? logDirectory)
    {
        var targetDir = string.IsNullOrWhiteSpace(logDirectory)
            ? GetDefaultLogDirectory()
            : logDirectory;

        Directory.CreateDirectory(targetDir);
        var logFile = Path.Combine(targetDir, "app-.log");

        return new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                path: logFile,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                shared: true,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();
    }

    public static string SanitizeForLog(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        return SensitiveQueryRegex().Replace(input, "$1=[REDACTED]");
    }
}
