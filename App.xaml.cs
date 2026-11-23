using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace YoutubeVideoGrabber
{
    /// <summary>
    /// Логика взаимодействия для App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static bool IsDarkTheme { get; private set; } = true;
        public static event Action? ThemeChanged;
        public static bool IsRussian { get; private set; } = true;
        public static event Action? LanguageChanged;

        public static void ToggleTheme()
        {
            IsDarkTheme = !IsDarkTheme;

            string themePath = IsDarkTheme ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml";
            var newTheme = new ResourceDictionary { Source = new Uri(themePath, UriKind.Relative) };

            var appResources = Current.Resources.MergedDictionaries;

            var oldTheme = appResources.FirstOrDefault(d => d.Source != null && d.Source.OriginalString.Contains("Theme.xaml"));
            if (oldTheme != null)
            {
                int index = appResources.IndexOf(oldTheme);
                appResources[index] = newTheme;
            }
            else
            {
                appResources.Add(newTheme);
            }

            ThemeChanged?.Invoke();
        }

        public static void ToggleLanguage()
        {
            IsRussian = !IsRussian;

            string langPath = IsRussian ? "Languages/Strings.ru.xaml" : "Languages/Strings.en.xaml";
            var newLang = new ResourceDictionary { Source = new Uri(langPath, UriKind.Relative) };

            var appResources = Current.Resources.MergedDictionaries;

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
    }
}
