using System.IO;
using System.Text.Json;
using System.Windows;
using YoutubeVideoGrabber.Settings;

namespace YoutubeVideoGrabber.Services;

public class LocalizationService
{
    private readonly AppSettings _settings;
    public bool IsRussian { get; private set; } = true;
    public event Action? LanguageChanged;

    public LocalizationService(AppSettings settings)
    {
        _settings = settings;
        IsRussian = settings.IsRussian;
        ApplyLanguageResource();
    }

    public void ToggleLanguage()
    {
        IsRussian = !IsRussian;
        _settings.IsRussian = IsRussian;
        _settings.Save();
        ApplyLanguageResource();
        LanguageChanged?.Invoke();
    }

    public string Get(string key)
    {
        if (Application.Current.TryFindResource(key) is string translated)
            return translated;
        return key;
    }

    private void ApplyLanguageResource()
    {
        string langPath = IsRussian ? "Languages/Strings.ru.xaml" : "Languages/Strings.en.xaml";
        var newLang = new ResourceDictionary { Source = new Uri(langPath, UriKind.Relative) };

        var appResources = Application.Current.Resources.MergedDictionaries;
        var oldLang = appResources.FirstOrDefault(d =>
            d.Source != null && d.Source.OriginalString.Contains("Strings."));

        if (oldLang != null)
            appResources[appResources.IndexOf(oldLang)] = newLang;
        else
            appResources.Add(newLang);
    }
}