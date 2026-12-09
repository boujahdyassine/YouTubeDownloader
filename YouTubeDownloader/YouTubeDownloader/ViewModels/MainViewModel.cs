using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YouTubeDownloader.Helpers;
using YouTubeDownloader.Models;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.ViewModels;

public enum AppPage
{
    Dashboard,
    NewDownload,
    DownloadQueue,
    DownloadHistory,
    Library,
    Settings,
    About
}

public sealed partial class MainViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly IThemeService _themeService;
    private readonly ILocalizationService _localizationService;
    private readonly IDownloadQueueService _queueService;
    private readonly IUpdateService _updateService;

    [ObservableProperty] private AppPage _currentPage = AppPage.Dashboard;
    [ObservableProperty] private PageViewModelBase _currentPageViewModel;
    [ObservableProperty] private string _currentPageTitle = "Dashboard";
    [ObservableProperty] private string _appVersion = "v1.0.0";
    [ObservableProperty] private string _updateStatusText = "Up to date";
    [ObservableProperty] private bool _isDarkTheme = true;
    [ObservableProperty] private FlowDirection _windowFlowDirection = FlowDirection.LeftToRight;
    [ObservableProperty] private int _activeDownloadCount;
    [ObservableProperty] private string _globalActivityText = "Idle";
    [ObservableProperty] private bool _hasActiveDownloads;

    public DashboardViewModel DashboardVm { get; }
    public NewDownloadViewModel NewDownloadVm { get; }
    public DownloadQueueViewModel QueueVm { get; }
    public DownloadHistoryViewModel HistoryVm { get; }
    public LibraryViewModel LibraryVm { get; }
    public SettingsViewModel SettingsVm { get; }
    public AboutViewModel AboutVm { get; }

    public MainViewModel(
        ISettingsService settingsService,
        IThemeService themeService,
        ILocalizationService localizationService,
        IDownloadQueueService queueService,
        IUpdateService updateService,
        IYouTubeMetadataService metadataService,
        IStorageRepository storage,
        IFileManagementService fileManagement,
        IStartupService startupService,
        IDialogService dialogService,
        IMediaProcessor mediaProcessor)
    {
        _settingsService = settingsService;
        _themeService = themeService;
        _localizationService = localizationService;
        _queueService = queueService;
        _updateService = updateService;

        DashboardVm = new DashboardViewModel(storage, queueService, fileManagement, settingsService, () => Navigate(AppPage.NewDownload));
        NewDownloadVm = new NewDownloadViewModel(metadataService, queueService, settingsService, dialogService, fileManagement, () => Navigate(AppPage.DownloadQueue));
        QueueVm = new DownloadQueueViewModel(queueService, fileManagement, dialogService);
        HistoryVm = new DownloadHistoryViewModel(storage, queueService, fileManagement, dialogService);
        LibraryVm = new LibraryViewModel(fileManagement, storage, settingsService, dialogService);
        SettingsVm = new SettingsViewModel(settingsService, themeService, localizationService, startupService, queueService, dialogService, mediaProcessor);
        AboutVm = new AboutViewModel(updateService, mediaProcessor, settingsService, fileManagement);

        _currentPageViewModel = DashboardVm;
        AppVersion = $"v{updateService.CurrentVersion}";

        _queueService.QueueActivityChanged += (_, _) => UpdateGlobalActivityIndicator();
        _localizationService.LanguageChanged += (_, lang) => ApplyLocalizationDirection(lang);
    }

    public async Task InitializeAsync()
    {
        var settings = _settingsService.Current;
        IsDarkTheme = settings.Theme == AppThemeMode.Dark;
        _themeService.ApplyTheme(settings.Theme, settings.AccentColorHex, settings.Density);
        _localizationService.SetLanguage(settings.Language);
        ApplyLocalizationDirection(settings.Language);

        await _queueService.InitializeAsync();
        await CurrentPageViewModel.OnNavigatedToAsync();

        var update = await _updateService.CheckForUpdatesAsync();
        UpdateStatusText = update.StatusMessage;
    }

    [RelayCommand]
    public void Navigate(AppPage page)
    {
        CurrentPage = page;
        CurrentPageViewModel = page switch
        {
            AppPage.Dashboard => DashboardVm,
            AppPage.NewDownload => NewDownloadVm,
            AppPage.DownloadQueue => QueueVm,
            AppPage.DownloadHistory => HistoryVm,
            AppPage.Library => LibraryVm,
            AppPage.Settings => SettingsVm,
            AppPage.About => AboutVm,
            _ => DashboardVm
        };

        CurrentPageTitle = page switch
        {
            AppPage.Dashboard => _localizationService.GetString("Nav_Dashboard"),
            AppPage.NewDownload => _localizationService.GetString("Nav_NewDownload"),
            AppPage.DownloadQueue => _localizationService.GetString("Nav_Queue"),
            AppPage.DownloadHistory => _localizationService.GetString("Nav_History"),
            AppPage.Library => _localizationService.GetString("Nav_Library"),
            AppPage.Settings => _localizationService.GetString("Nav_Settings"),
            AppPage.About => _localizationService.GetString("Nav_About"),
            _ => "Dashboard"
        };

        _ = CurrentPageViewModel.OnNavigatedToAsync();
    }

    [RelayCommand]
    private async Task ToggleThemeAsync()
    {
        IsDarkTheme = !IsDarkTheme;
        var nextTheme = IsDarkTheme ? AppThemeMode.Dark : AppThemeMode.Light;
        var settings = _settingsService.Current;
        settings.Theme = nextTheme;
        _themeService.ApplyTheme(nextTheme, settings.AccentColorHex, settings.Density);
        await _settingsService.SaveAsync(settings);
    }

    private void ApplyLocalizationDirection(AppLanguage language)
    {
        WindowFlowDirection = language == AppLanguage.Arabic
            ? FlowDirection.RightToLeft
            : FlowDirection.LeftToRight;

        // Refresh title in active language
        Navigate(CurrentPage);
    }

    private void UpdateGlobalActivityIndicator()
    {
        var active = _queueService.ActiveCount;
        var speed = _queueService.TotalBytesPerSecond;
        ActiveDownloadCount = active;
        HasActiveDownloads = active > 0;
        GlobalActivityText = active > 0
            ? $"{active} active · {FormattingHelper.FormatSpeed(speed)}"
            : "Idle";
    }
}
