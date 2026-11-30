using System.Windows;

namespace YoutubeVideoGrabber
{
    /// <summary>
    /// Логика взаимодействия для Window1.xaml
    /// </summary>
    public partial class HelpWindow : Window
    {
        public HelpWindow()
        {
            InitializeComponent();

            App.ThemeService.ThemeChanged += UpdateThemeIcon;

            UpdateThemeIcon();
        }

        private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
        {
            App.ThemeService.ToggleTheme();
        }

        private void UpdateThemeIcon()
        {
            if (App.ThemeService.IsDarkTheme)
            {
                SunIcon.Visibility = Visibility.Visible;
                MoonIcon.Visibility = Visibility.Collapsed;
            }
            else
            {
                SunIcon.Visibility = Visibility.Collapsed;
                MoonIcon.Visibility = Visibility.Visible;
            }
        }

        private void LanguageButton_Click(object sender, RoutedEventArgs e)
        {
            App.LocalizationService.ToggleLanguage();
        }

        protected override void OnClosed(EventArgs e)
        {
            App.ThemeService.ThemeChanged -= UpdateThemeIcon;
            base.OnClosed(e);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }


    }
}
