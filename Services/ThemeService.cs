using System.IO;
using System.Text.Json;
using System.Windows;
using YoutubeVideoGrabber.Settings;

namespace YoutubeVideoGrabber.Services;

public class ThemeService
{
    private readonly AppSettings _settings;
    public bool IsDarkTheme { get; private set; } = true;
    public event Action? ThemeChanged;

    public ThemeService(AppSettings settings)
    {
        _settings = settings;
        IsDarkTheme = settings.IsDarkTheme;
        ApplyThemeResource();
    }

    public void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        _settings.IsDarkTheme = IsDarkTheme;
        _settings.Save();
        ApplyThemeResource();
        ThemeChanged?.Invoke();
    }

    private void ApplyThemeResource()
    {
        string themePath = IsDarkTheme ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml";
        var newTheme = new ResourceDictionary { Source = new Uri(themePath, UriKind.Relative) };

        var appResources = Application.Current.Resources.MergedDictionaries;
        var oldTheme = appResources.FirstOrDefault(d =>
            d.Source != null && d.Source.OriginalString.Contains("Theme.xaml"));

        if (oldTheme != null)
            appResources[appResources.IndexOf(oldTheme)] = newTheme;
        else
            appResources.Add(newTheme);
    }
}