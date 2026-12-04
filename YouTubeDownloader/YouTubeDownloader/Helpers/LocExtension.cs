using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using YouTubeDownloader.Services;

namespace YouTubeDownloader.Helpers;

public sealed class LocalizationBindingProxy : INotifyPropertyChanged
{
    public static LocalizationBindingProxy Instance { get; } = new();

    private ILocalizationService? _localizationService;

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Attach(ILocalizationService localizationService)
    {
        if (_localizationService is not null)
        {
            _localizationService.LanguageChanged -= OnLanguageChanged;
        }

        _localizationService = localizationService;
        _localizationService.LanguageChanged += OnLanguageChanged;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
    }

    public string this[string key] => _localizationService?.GetString(key) ?? key;

    private void OnLanguageChanged(object? sender, Models.AppLanguage e)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
    }
}

[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension : MarkupExtension
{
    public string Key { get; set; } = string.Empty;

    public LocExtension()
    {
    }

    public LocExtension(string key)
    {
        Key = key;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var binding = new Binding($"[{Key}]")
        {
            Source = LocalizationBindingProxy.Instance,
            Mode = BindingMode.OneWay
        };

        return binding.ProvideValue(serviceProvider);
    }
}
