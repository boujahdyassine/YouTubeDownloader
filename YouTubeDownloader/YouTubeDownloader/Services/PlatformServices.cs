using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using YouTubeDownloader.Models;

namespace YouTubeDownloader.Services;

public sealed class StartupService : IStartupService
{
    private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppValueName = "YouDMYouTubeDownloader";
    private readonly ILogger<StartupService> _logger;

    public StartupService(ILogger<StartupService> logger)
    {
        _logger = logger;
    }

    public bool IsStartupEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: false);
            return key?.GetValue(AppValueName) is string value && !string.IsNullOrWhiteSpace(value);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to read Windows startup registry key.");
            return false;
        }
    }

    public void SetStartupEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: true);
            if (key is null)
            {
                return;
            }

            if (enabled)
            {
                var exePath = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exePath))
                {
                    key.SetValue(AppValueName, $"\"{exePath}\" --minimized");
                }
            }
            else
            {
                key.DeleteValue(AppValueName, throwOnMissingValue: false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to update Windows startup registry key.");
        }
    }
}

public sealed class Win32TrayNotificationService : INotificationService, IDisposable
{
    private const int NifMessage = 0x01;
    private const int NifIcon = 0x02;
    private const int NifTip = 0x04;
    private const int NifInfo = 0x10;
    private const int NimAdd = 0x00;
    private const int NimModify = 0x01;
    private const int NimDelete = 0x02;
    private const int NiifInfo = 0x01;
    private const int NiifError = 0x03;

    private bool _iconAdded;
    private IntPtr _windowHandle;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(int dwMessage, ref NotifyIconData lpData);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uID;
        public int uFlags;
        public int uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public int dwState;
        public int dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public int uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public int dwInfoFlags;
    }

    public void EnsureTrayIcon(IntPtr windowHandle, int callbackMessageId)
    {
        if (windowHandle == IntPtr.Zero || _iconAdded)
        {
            return;
        }

        _windowHandle = windowHandle;
        var data = new NotifyIconData
        {
            cbSize = Marshal.SizeOf<NotifyIconData>(),
            hWnd = _windowHandle,
            uID = 1001,
            uFlags = NifMessage | NifIcon | NifTip,
            uCallbackMessage = callbackMessageId,
            hIcon = LoadIcon(IntPtr.Zero, new IntPtr(32512)), // IDI_APPLICATION fallback
            szTip = "YouDM YouTube Downloader"
        };

        _iconAdded = Shell_NotifyIcon(NimAdd, ref data);
    }

    public void NotifyDownloadCompleted(string title, string? filePath)
    {
        ShowBalloon("Download completed", title, NiifInfo);
    }

    public void NotifyDownloadFailed(string title, string reason)
    {
        ShowBalloon("Download failed", $"{title}: {reason}", NiifError);
    }

    private void ShowBalloon(string heading, string body, int infoFlag)
    {
        if (!_iconAdded || _windowHandle == IntPtr.Zero)
        {
            return;
        }

        var data = new NotifyIconData
        {
            cbSize = Marshal.SizeOf<NotifyIconData>(),
            hWnd = _windowHandle,
            uID = 1001,
            uFlags = NifInfo,
            szInfoTitle = heading.Length > 60 ? heading[..60] : heading,
            szInfo = body.Length > 240 ? body[..240] : body,
            dwInfoFlags = infoFlag
        };

        Shell_NotifyIcon(NimModify, ref data);
    }

    public void Dispose()
    {
        if (!_iconAdded || _windowHandle == IntPtr.Zero)
        {
            return;
        }

        var data = new NotifyIconData
        {
            cbSize = Marshal.SizeOf<NotifyIconData>(),
            hWnd = _windowHandle,
            uID = 1001
        };

        Shell_NotifyIcon(NimDelete, ref data);
        _iconAdded = false;
    }
}

public sealed class UpdateService : IUpdateService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<UpdateService> _logger;

    public string CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    public UpdateService(HttpClient httpClient, ILogger<UpdateService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                "https://api.github.com/repos/boujahdyassine/YouTubeDownloader/releases/latest");
            request.Headers.UserAgent.ParseAdd("YouDM-YouTubeDownloader/1.0");

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new UpdateCheckResult
                {
                    IsUpdateAvailable = false,
                    CurrentVersion = CurrentVersion,
                    LatestVersion = CurrentVersion,
                    ReleaseNotesUrl = "https://github.com/boujahdyassine/YouTubeDownloader/releases",
                    StatusMessage = "Up to date"
                };
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var tag = doc.RootElement.TryGetProperty("tag_name", out var tagEl)
                ? tagEl.GetString()?.TrimStart('v', 'V') ?? CurrentVersion
                : CurrentVersion;

            var htmlUrl = doc.RootElement.TryGetProperty("html_url", out var urlEl)
                ? urlEl.GetString()
                : "https://github.com/boujahdyassine/YouTubeDownloader/releases";

            var body = doc.RootElement.TryGetProperty("body", out var bodyEl)
                ? bodyEl.GetString()
                : null;

            var hasNewer = Version.TryParse(tag, out var latestVer) &&
                           Version.TryParse(CurrentVersion, out var curVer) &&
                           latestVer > curVer;

            return new UpdateCheckResult
            {
                IsUpdateAvailable = hasNewer,
                CurrentVersion = CurrentVersion,
                LatestVersion = tag,
                ReleaseNotesUrl = htmlUrl,
                ReleaseNotesBody = body,
                StatusMessage = hasNewer ? $"Update v{tag} available" : "Up to date"
            };
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Update check skipped or offline.");
            return new UpdateCheckResult
            {
                IsUpdateAvailable = false,
                CurrentVersion = CurrentVersion,
                LatestVersion = CurrentVersion,
                ReleaseNotesUrl = "https://github.com/boujahdyassine/YouTubeDownloader/releases",
                StatusMessage = "Offline"
            };
        }
    }
}

public sealed class WpfDialogService : IDialogService
{
    public string? BrowseFolder(string title, string? initialPath = null)
    {
        var dialog = new OpenFolderDialog
        {
            Title = title,
            InitialDirectory = initialPath ?? string.Empty
        };

        return dialog.ShowDialog(Application.Current?.MainWindow) == true ? dialog.FolderName : null;
    }

    public string? BrowseExecutable(string title, string filter)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = filter,
            CheckFileExists = true
        };

        return dialog.ShowDialog(Application.Current?.MainWindow) == true ? dialog.FileName : null;
    }

    public string? SaveTextFile(string title, string defaultFileName, string content)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            FileName = defaultFileName,
            Filter = "Text Files (*.txt)|*.txt|All Files (*.*)|*.*",
            DefaultExt = ".txt"
        };

        if (dialog.ShowDialog(Application.Current?.MainWindow) != true)
        {
            return null;
        }

        System.IO.File.WriteAllText(dialog.FileName, content);
        return dialog.FileName;
    }

    public void CopyToClipboard(string text)
    {
        Clipboard.SetText(text ?? string.Empty);
    }

    public bool Confirm(string title, string message)
    {
        return MessageBox.Show(
            Application.Current?.MainWindow,
            message,
            title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question) == MessageBoxResult.Yes;
    }

    public void ShowError(string title, string message)
    {
        MessageBox.Show(
            Application.Current?.MainWindow,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    public void ShowInfo(string title, string message)
    {
        MessageBox.Show(
            Application.Current?.MainWindow,
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}
