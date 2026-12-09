using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using YouTubeDownloader.Services;

namespace YouTubeDownloader;

public partial class MainWindow : Window
{
    private const int TrayCallbackMessage = 0x8000 + 1;
    private const int WmLbuttonDblClk = 0x0203;
    private const int WmRbuttonUp = 0x0205;
    private const int MenuOpenId = 1001;
    private const int MenuExitId = 1002;

    private readonly ISettingsService _settingsService;
    private readonly Win32TrayNotificationService _trayService;
    private readonly IDownloadQueueService _queueService;
    private readonly IDialogService _dialogService;
    private bool _allowExit;

    [DllImport("user32.dll")]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, uint uIDNewItem, string lpNewItem);

    [DllImport("user32.dll")]
    private static extern int TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointStruct lpPoint);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [StructLayout(LayoutKind.Sequential)]
    private struct PointStruct
    {
        public int X;
        public int Y;
    }

    public MainWindow(
        ISettingsService settingsService,
        Win32TrayNotificationService trayService,
        IDownloadQueueService queueService,
        IDialogService dialogService)
    {
        _settingsService = settingsService;
        _trayService = trayService;
        _queueService = queueService;
        _dialogService = dialogService;
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var source = HwndSource.FromHwnd(handle);
        source?.AddHook(WndProc);
        _trayService.EnsureTrayIcon(handle, TrayCallbackMessage);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == TrayCallbackMessage)
        {
            var mouseMsg = lParam.ToInt32();
            if (mouseMsg == WmLbuttonDblClk)
            {
                RestoreFromTray();
                handled = true;
            }
            else if (mouseMsg == WmRbuttonUp)
            {
                ShowTrayContextMenu(hwnd);
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    private void ShowTrayContextMenu(IntPtr hwnd)
    {
        var menu = CreatePopupMenu();
        if (menu == IntPtr.Zero)
        {
            return;
        }

        try
        {
            AppendMenu(menu, 0x0000, MenuOpenId, "Open YouDM");
            AppendMenu(menu, 0x0000, MenuExitId, "Exit");

            GetCursorPos(out var pt);
            SetForegroundWindow(hwnd);
            var cmd = TrackPopupMenu(menu, 0x0100 | 0x0002, pt.X, pt.Y, 0, hwnd, IntPtr.Zero);
            if (cmd == MenuOpenId)
            {
                RestoreFromTray();
            }
            else if (cmd == MenuExitId)
            {
                _allowExit = true;
                Close();
            }
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        if (_settingsService.Current.MinimizeToTray)
        {
            Hide();
            return;
        }

        if (!ConfirmExitIfNeeded())
        {
            return;
        }

        _allowExit = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowExit && _settingsService.Current.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        if (!_allowExit && !ConfirmExitIfNeeded())
        {
            e.Cancel = true;
            return;
        }

        base.OnClosing(e);
    }

    private bool ConfirmExitIfNeeded()
    {
        var active = _queueService.ActiveCount;
        if (active > 0)
        {
            return _dialogService.Confirm(
                "Downloads in Progress",
                $"{active} download(s) are currently running. Are you sure you want to exit?");
        }

        if (_settingsService.Current.ConfirmBeforeExit)
        {
            return _dialogService.Confirm(
                "Exit YouDM",
                "Are you sure you want to close YouDM YouTube Downloader?");
        }

        return true;
    }

    public void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }
}
