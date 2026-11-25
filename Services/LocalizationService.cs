using System;
using System.Linq;
using System.Windows;

namespace YoutubeVideoGrabber.Services
{
    public class LocalizationService
    {
        public bool IsRussian { get; private set; } = true;
        public event Action? LanguageChanged;

        public void ToggleLanguage()
        {
            IsRussian = !IsRussian;

            string langPath = IsRussian ? "Languages/Strings.ru.xaml" : "Languages/Strings.en.xaml";
            var newLang = new ResourceDictionary { Source = new Uri(langPath, UriKind.Relative) };

            var appResources = Application.Current.Resources.MergedDictionaries;

            var oldLang = appResources.FirstOrDefault(d => d.Source != null && d.Source.OriginalString.Contains("Strings."));

            if (oldLang != null)
            {
                int index = appResources.IndexOf(oldLang);
                appResources[index] = newLang;
            }
            else
            {
                appResources.Add(newLang);
            }

            LanguageChanged?.Invoke();
        }

        public string Get(string key)
        {
            if (Application.Current.TryFindResource(key) is string translated)
                return translated;
            return key;
        }
    }
}