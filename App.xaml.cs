using System.Windows;
using YoutubeVideoGrabber.Services;
using YoutubeVideoGrabber.Settings;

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
        public static ToolUpdater ToolUpdater { get; private set; } = null!;

        private readonly CancellationTokenSource _shutdownCts = new();

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var settings = AppSettings.Load();

            ThemeService = new ThemeService(settings);
            LocalizationService = new LocalizationService(settings);
            DownloadManager = new DownloadManager(new DownloadService());
            ToolUpdater = new ToolUpdater();

            _ = ToolUpdater.UpdateAllAsync(_shutdownCts.Token);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _shutdownCts.Cancel();
            DownloadManager.Dispose();
            _shutdownCts.Dispose();
            base.OnExit(e);
        }
    }
}
