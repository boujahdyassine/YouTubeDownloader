using System.Net.Http;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using YouTubeDownloader.Data;
using YouTubeDownloader.DownloadEngine;
using YouTubeDownloader.Helpers;
using YouTubeDownloader.Logging;
using YouTubeDownloader.MediaProcessing;
using YouTubeDownloader.Services;
using YouTubeDownloader.Settings;
using YouTubeDownloader.ViewModels;

namespace YouTubeDownloader;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;
    private Serilog.Core.Logger? _serilogLogger;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            _serilogLogger?.Error(args.Exception, "Unhandled UI exception");
            MessageBox.Show(
                $"An unexpected error occurred:\n{args.Exception.Message}",
                "StreamVault YouTube Downloader",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        var bootstrapSettings = new SettingsService(
            LoggerFactory.Create(_ => { }).CreateLogger<SettingsService>());
        await bootstrapSettings.LoadAsync();

        _serilogLogger = LoggerConfigurator.CreateLogger(bootstrapSettings.Current.LogDirectory);

        var services = new ServiceCollection();
        ConfigureServices(services, bootstrapSettings);
        _serviceProvider = services.BuildServiceProvider();

        var localization = _serviceProvider.GetRequiredService<ILocalizationService>();
        LocalizationBindingProxy.Instance.Attach(localization);

        var mainVm = _serviceProvider.GetRequiredService<MainViewModel>();
        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.DataContext = mainVm;

        await mainVm.InitializeAsync();

        var startMinimized = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));
        if (startMinimized)
        {
            mainWindow.WindowState = WindowState.Minimized;
        }

        mainWindow.Show();
    }

    private void ConfigureServices(IServiceCollection services, SettingsService loadedSettingsService)
    {
        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            if (_serilogLogger is not null)
            {
                builder.AddSerilog(_serilogLogger, dispose: false);
            }
        });

        services.AddSingleton<ISettingsService>(loadedSettingsService);
        services.AddSingleton(_ =>
        {
            var timeoutSeconds = Math.Clamp(loadedSettingsService.Current.NetworkTimeoutSeconds, 10, 600);
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(timeoutSeconds)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36");
            return client;
        });

        services.AddSingleton<IStorageRepository, SqliteStorageRepository>();
        services.AddSingleton<IFileManagementService, FileManagementService>();
        services.AddSingleton<IMediaProcessor, FFmpegMediaProcessor>();
        services.AddSingleton<IMetadataTaggingService, MetadataTaggingService>();
        services.AddSingleton<IYouTubeMetadataService, YouTubeMetadataService>();
        services.AddSingleton<IDownloadEngine, YouTubeDownloadEngine>();
        services.AddSingleton<Win32TrayNotificationService>();
        services.AddSingleton<INotificationService>(sp => sp.GetRequiredService<Win32TrayNotificationService>());
        services.AddSingleton<IDownloadQueueService, DownloadQueueService>();
        services.AddSingleton<ILocalizationService, LocalizationService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IStartupService, StartupService>();
        services.AddSingleton<IUpdateService, UpdateService>();
        services.AddSingleton<IDialogService, WpfDialogService>();

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_serviceProvider is not null)
        {
            if (_serviceProvider.GetService<Win32TrayNotificationService>() is { } tray)
            {
                tray.Dispose();
            }

            _serviceProvider.Dispose();
        }

        _serilogLogger?.Dispose();
        base.OnExit(e);
    }
}
