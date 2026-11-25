using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using YoutubeVideoGrabber.Services;

namespace YoutubeVideoGrabber
{
    /// <summary>
    /// Логика взаимодействия для App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static ThemeService ThemeService { get; } = new();
        public static LocalizationService LocalizationService { get; } = new();
    }
}
