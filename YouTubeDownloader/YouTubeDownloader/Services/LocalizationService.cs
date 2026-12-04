using System.Globalization;
using System.Resources;
using YouTubeDownloader.Models;

namespace YouTubeDownloader.Services;

public sealed class LocalizationService : ILocalizationService
{
    private readonly ResourceManager _resourceManager;
    private CultureInfo _currentCulture = new("en");

    public AppLanguage CurrentLanguage { get; private set; } = AppLanguage.English;
    public event EventHandler<AppLanguage>? LanguageChanged;

    public LocalizationService()
    {
        _resourceManager = new ResourceManager("YouTubeDownloader.Resources.Strings", typeof(LocalizationService).Assembly);
    }

    public void SetLanguage(AppLanguage language)
    {
        CurrentLanguage = language;
        var cultureCode = language switch
        {
            AppLanguage.French => "fr",
            AppLanguage.Arabic => "ar",
            _ => "en"
        };

        _currentCulture = new CultureInfo(cultureCode);
        CultureInfo.CurrentUICulture = _currentCulture;
        CultureInfo.CurrentCulture = _currentCulture;

        LanguageChanged?.Invoke(this, language);
    }

    public string GetString(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        try
        {
            return _resourceManager.GetString(key, _currentCulture) ?? key;
        }
        catch
        {
            return key;
        }
    }
}
