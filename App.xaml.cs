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
        public static ThemeService ThemeService { get; private set; } = null!;
        public static LocalizationService LocalizationService { get; private set; } = null!;
        public static DownloadManager DownloadManager { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            ThemeService = new ThemeService();
            LocalizationService = new LocalizationService();
            DownloadManager = new DownloadManager(new DownloadService());
        }
    }
}
