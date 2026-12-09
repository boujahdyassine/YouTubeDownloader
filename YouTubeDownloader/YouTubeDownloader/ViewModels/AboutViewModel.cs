using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.ViewModels;

public sealed partial class AboutViewModel : PageViewModelBase
{
    private readonly IUpdateService _updateService;
    private readonly IMediaProcessor _mediaProcessor;
    private readonly ISettingsService _settingsService;
    private readonly IFileManagementService _fileManagement;

    [ObservableProperty] private string _appVersion = "1.0.0";
    [ObservableProperty] private string _updateStatus = "Not checked";
    [ObservableProperty] private bool _isUpdateAvailable;
    [ObservableProperty] private string? _releaseNotesUrl;
    [ObservableProperty] private string? _releaseNotesBody;
    [ObservableProperty] private string _ffmpegVersion = "Checking...";
    [ObservableProperty] private string _runtimeInfo = ".NET 8.0 (Windows x64)";
    [ObservableProperty] private bool _isCheckingUpdates;

    public string CreatorName => "Yassine Boujahd";
    public string CreatorGitHubUrl => "https://github.com/boujahdyassine";

    public AboutViewModel(
        IUpdateService updateService,
        IMediaProcessor mediaProcessor,
        ISettingsService settingsService,
        IFileManagementService fileManagement)
    {
        _updateService = updateService;
        _mediaProcessor = mediaProcessor;
        _settingsService = settingsService;
        _fileManagement = fileManagement;
        AppVersion = updateService.CurrentVersion;
    }

    public override async Task OnNavigatedToAsync()
    {
        FfmpegVersion = await _mediaProcessor.GetFFmpegVersionAsync(_settingsService.Current.FFmpegPath);
        await CheckForUpdatesAsync();
    }

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        IsCheckingUpdates = true;
        try
        {
            var result = await _updateService.CheckForUpdatesAsync();
            UpdateStatus = result.StatusMessage;
            IsUpdateAvailable = result.IsUpdateAvailable;
            ReleaseNotesUrl = result.ReleaseNotesUrl;
            ReleaseNotesBody = result.ReleaseNotesBody;
        }
        finally
        {
            IsCheckingUpdates = false;
        }
    }

    [RelayCommand]
    private void OpenReleasePage()
    {
        var url = !string.IsNullOrWhiteSpace(ReleaseNotesUrl)
            ? ReleaseNotesUrl
            : "https://github.com/boujahdyassine/YouTubeDownloader/releases";

        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }

    [RelayCommand]
    private void OpenGitHubProfile()
    {
        Process.Start(new ProcessStartInfo(CreatorGitHubUrl) { UseShellExecute = true });
    }

    [RelayCommand]
    private void OpenLogsFolder()
    {
        _fileManagement.TryOpenDirectory(_settingsService.Current.LogDirectory, out _);
    }
}
