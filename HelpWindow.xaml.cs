using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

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

            App.ThemeChanged += UpdateThemeIcon;
            App.LanguageChanged += UpdateLanguageUI;

            UpdateThemeIcon();
        }

        private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
        {
            App.ToggleTheme();
        }

        private void UpdateThemeIcon()
        {
            if (App.IsDarkTheme)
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
            App.ToggleLanguage();
        }

        public void UpdateLanguageUI()
        {

        }

        protected override void OnClosed(EventArgs e)
        {
            App.ThemeChanged -= UpdateThemeIcon;
            App.LanguageChanged -= UpdateLanguageUI;
            base.OnClosed(e);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }


    }
}
