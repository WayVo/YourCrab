using System;
using System.Linq;
using System.Windows;

namespace YoutubeVideoGrabber.Services
{
    public class ThemeService
    {
        public bool IsDarkTheme { get; private set; } = true;
        public event Action? ThemeChanged;

        public void ToggleTheme()
        {
            IsDarkTheme = !IsDarkTheme;

            string themePath = IsDarkTheme ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml";
            var newTheme = new ResourceDictionary { Source = new Uri(themePath, UriKind.Relative) };

            var appResources = Application.Current.Resources.MergedDictionaries;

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
    }
}