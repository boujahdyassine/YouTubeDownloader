using System.Windows;
using System.Windows.Media;
using YouTubeDownloader.Models;

namespace YouTubeDownloader.Services;

public sealed class ThemeService : IThemeService
{
    public void ApplyTheme(AppThemeMode theme, string accentColorHex, LayoutDensity density)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        var merged = app.Resources.MergedDictionaries;
        var themeUri = theme == AppThemeMode.Light
            ? new Uri("pack://application:,,,/Themes/LightTheme.xaml", UriKind.Absolute)
            : new Uri("pack://application:,,,/Themes/DarkTheme.xaml", UriKind.Absolute);

        var existingTheme = merged.FirstOrDefault(d =>
            d.Source is not null &&
            (d.Source.OriginalString.Contains("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
             d.Source.OriginalString.Contains("LightTheme.xaml", StringComparison.OrdinalIgnoreCase)));

        if (existingTheme is not null)
        {
            merged.Remove(existingTheme);
        }

        merged.Insert(0, new ResourceDictionary { Source = themeUri });

        // Apply custom accent color dynamically
        if (ColorConverter.ConvertFromString(accentColorHex) is Color accentColor)
        {
            var secondary = theme == AppThemeMode.Light
                ? Color.FromRgb(
                    (byte)Math.Max(0, accentColor.R - 18),
                    (byte)Math.Max(0, accentColor.G - 22),
                    (byte)Math.Max(0, accentColor.B - 10))
                : Color.FromRgb(
                    (byte)Math.Min(255, accentColor.R + 28),
                    (byte)Math.Min(255, accentColor.G + 36),
                    (byte)Math.Min(255, accentColor.B + 8));

            app.Resources["AccentPrimaryColor"] = accentColor;
            app.Resources["AccentSecondaryColor"] = secondary;
            app.Resources["AccentPrimaryBrush"] = new SolidColorBrush(accentColor);
            app.Resources["AccentSecondaryBrush"] = new SolidColorBrush(secondary);
            app.Resources["AccentSoftBrush"] = new SolidColorBrush(
                Color.FromArgb(theme == AppThemeMode.Light ? (byte)26 : (byte)34, accentColor.R, accentColor.G, accentColor.B));
        }

        // Apply density spacing
        app.Resources["CardPadding"] = density == LayoutDensity.Compact ? new Thickness(12) : new Thickness(18);
        app.Resources["RowVerticalPadding"] = density == LayoutDensity.Compact ? new Thickness(10, 8, 10, 8) : new Thickness(14, 12, 14, 12);
    }
}
