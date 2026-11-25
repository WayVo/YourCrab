using QuestPDF.Fluent;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Xceed.Words.NET;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;
using YoutubeVideoGrabber.Helpers;
using YoutubeVideoGrabber.Services;

namespace YoutubeVideoGrabber
{
    public partial class MainWindow : Window
    {
        private readonly DownloadService _downloadService;
        private VideoData? _currentVideoData;
        private string _currentErrorKey = "ErrorDefault";

        private List<QualityOption> _allVideoQualities = new();
        private List<AudioTrackOption> _allAudioTracks = new();

        private readonly Dictionary<Button, CancellationTokenSource> _activeDownloads = new();

        private int _logoClickCount = 0;
        private bool _isEasterEggActivated = false;

        public MainWindow()
        {
            InitializeComponent();

            _downloadService = new DownloadService();

            ShowEmptyState();
            App.ThemeService.ThemeChanged += UpdateThemeIcon;
            App.LocalizationService.LanguageChanged += UpdateLanguageUI;
        }

        private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
        {
            App.ThemeService.ToggleTheme();
        }

        public void UpdateThemeIcon()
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

        public void UpdateLanguageUI()
        {
            if (CenterIconContainer.Visibility == Visibility.Visible)
            {
                if (SmileyContainer.Visibility == Visibility.Visible)
                {
                    TitleTextBlock.Text = App.LocalizationService.Get("EmptyTitle");
                    AuthorTextBlock.Text = App.LocalizationService.Get("EmptyAuthor");
                    DurationTextBlock.Text = App.LocalizationService.Get("EmptyDuration");
                }
                else if (LoadingIcon.Visibility == Visibility.Visible)
                {
                    TitleTextBlock.Text = App.LocalizationService.Get("LoadingText");
                    AuthorTextBlock.Text = "...";
                    DurationTextBlock.Text = "...";
                }
                else if (ErrorContainer.Visibility == Visibility.Visible)
                {
                    TitleTextBlock.Text = App.LocalizationService.Get("ErrorTitle");
                    AuthorTextBlock.Text = GetTranslatedError(_currentErrorKey);
                    DurationTextBlock.Text = "";
                }
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            App.ThemeService.ThemeChanged -= UpdateThemeIcon;
            App.LocalizationService.LanguageChanged -= UpdateLanguageUI;
            base.OnClosed(e);
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            UrlTextBox.Focus();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Отменяем все активные загрузки
            foreach (var cts in _activeDownloads.Values)
            {
                cts.Cancel();
            }
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                // Если окно развернуто на весь экран, при перетаскивании возвращаем ему нормальный вид
                if (WindowState == WindowState.Maximized)
                {
                    WindowState = WindowState.Normal;
                    // Корректируем позицию, чтобы окно не улетало
                    var mousePos = e.GetPosition(this);
                    Left = Left + mousePos.X - (Width / 2);
                    Top = 0;
                }
                this.DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;

                MaximizeIcon.Data = (Geometry)FindResource("IconMaximize");
            }
            else
            {
                this.WindowState = WindowState.Maximized;

                MaximizeIcon.Data = (Geometry)FindResource("IconRestore");
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        
    // ==========================================
    // ПОИСК ИНФОРМАЦИИ
    // ==========================================
    private async void GetInfoButton_Click(object sender, RoutedEventArgs e)
        {
            var url = UrlTextBox.Text.Trim();

            // Проверка на пустоту или плейсхолдер
            if (string.IsNullOrWhiteSpace(url) || url == "https://www.youtube.com")
            {
                MessageBox.Show(App.LocalizationService.Get("ErrorEmptyUrl"));
                return;
            }

            try
            {
                ResetDownloadUI();
                ShowLoadingState();

                _currentVideoData = await _downloadService.GetVideoDataAsync(url);

                ShowLoadedState();
            }
            catch (Exception ex)
            {
                string errorText = ex.Message;

                if (errorText.Contains("Private video") || errorText.Contains("Video unavailable"))
                    ShowErrorState("ErrorPrivate");
                else if (errorText.Contains("age") || errorText.Contains("Sign in to confirm"))
                    ShowErrorState("ErrorAgeRestricted");
                else
                    ShowErrorState("ErrorNotFound");
            }
        }

        // ==========================================
        // УПРАВЛЕНИЕ СОСТОЯНИЯМИ ИНТЕРФЕЙСА
        // ==========================================

        private void AnimateBackground(Color targetColor, double durationSeconds = 0.8)
        {
            if (PreviewBorder.Background is not SolidColorBrush brush)
            {
                brush = new SolidColorBrush(Colors.Transparent);
                PreviewBorder.Background = brush;
            }

            ColorAnimation colorAnimation = new ColorAnimation
            {
                To = targetColor,
                Duration = TimeSpan.FromSeconds(durationSeconds),
                FillBehavior = FillBehavior.HoldEnd,
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };

            brush.BeginAnimation(SolidColorBrush.ColorProperty, colorAnimation);
        }

        private void ShowEmptyState()
        {
            AnimateBackground((Color)ColorConverter.ConvertFromString("#313131"));
            StopSpinner();

            PreviewImage.BeginAnimation(UIElement.OpacityProperty, null);
            PreviewImage.Opacity = 0;
            PreviewImage.Visibility = Visibility.Collapsed;

            CenterIconContainer.Visibility = Visibility.Visible;
            SmileyContainer.Visibility = Visibility.Visible;
            ErrorContainer.Visibility = Visibility.Collapsed;
            LoadingIcon.Visibility = Visibility.Collapsed;

            SmileyNormal.BeginAnimation(UIElement.OpacityProperty, null);
            SmileyHover.BeginAnimation(UIElement.OpacityProperty, null);
            SmileyNormal.Opacity = 1;
            SmileyHover.Opacity = 0;

            TitleTextBlock.Text = App.LocalizationService.Get("EmptyTitle");
            AuthorTextBlock.Text = App.LocalizationService.Get("EmptyAuthor");
            DurationTextBlock.Text = App.LocalizationService.Get("EmptyDuration");

            RightDownloadPanel.Visibility = Visibility.Collapsed;
        }



        private void ShowLoadingState()
        {
            AnimateBackground((Color)ColorConverter.ConvertFromString("#0A0A0A"));

            PreviewImage.BeginAnimation(UIElement.OpacityProperty, null);
            PreviewImage.Opacity = 0;
            PreviewImage.Visibility = Visibility.Collapsed;

            CenterIconContainer.Visibility = Visibility.Visible;
            SmileyContainer.Visibility = Visibility.Collapsed;
            ErrorContainer.Visibility = Visibility.Collapsed;
            LoadingIcon.Visibility = Visibility.Visible;

            StartSpinner();

            TitleTextBlock.Text = App.LocalizationService.Get("LoadingText");
            AuthorTextBlock.Text = "...";
            DurationTextBlock.Text = "...";

            RightDownloadPanel.Visibility = Visibility.Collapsed;
        }

        private void ShowErrorState(string errorKey = "ErrorDefault")
        {
            _currentErrorKey = errorKey;

            AnimateBackground((Color)ColorConverter.ConvertFromString("#313131"));
            StopSpinner();

            PreviewImage.BeginAnimation(UIElement.OpacityProperty, null);
            PreviewImage.Opacity = 0;
            PreviewImage.Visibility = Visibility.Collapsed;

            CenterIconContainer.Visibility = Visibility.Visible;
            SmileyContainer.Visibility = Visibility.Collapsed;
            ErrorContainer.Visibility = Visibility.Visible;
            LoadingIcon.Visibility = Visibility.Collapsed;

            ErrorNormal.BeginAnimation(UIElement.OpacityProperty, null);
            ErrorHover.BeginAnimation(UIElement.OpacityProperty, null);
            ErrorNormal.Opacity = 1;
            ErrorHover.Opacity = 0;

            TitleTextBlock.Text = App.LocalizationService.Get("ErrorTitle");
            AuthorTextBlock.Text = GetTranslatedError(_currentErrorKey);
            DurationTextBlock.Text = "";

            RightDownloadPanel.Visibility = Visibility.Collapsed;
        }

        private string GetTranslatedError(string keyOrText)
        {
            if (Application.Current.TryFindResource(keyOrText) is string translated)
                return translated;
            return keyOrText;
        }

        private void StartSpinner()
        {
            var rotateTransform = new RotateTransform();
            LoadingIcon.RenderTransform = rotateTransform;

            var animation = new DoubleAnimation
            {
                From = 0,
                To = -360,
                Duration = TimeSpan.FromSeconds(2),
                RepeatBehavior = RepeatBehavior.Forever
            };

            rotateTransform.BeginAnimation(RotateTransform.AngleProperty, animation);
        }

        private void StopSpinner()
        {
            if (LoadingIcon.RenderTransform is RotateTransform rotateTransform)
            {
                rotateTransform.BeginAnimation(RotateTransform.AngleProperty, null);
            }

            LoadingIcon.RenderTransform = Transform.Identity;
        }

        private void ShowLoadedState()
        {
            if (_currentVideoData == null) return;

            AnimateBackground((Color)ColorConverter.ConvertFromString("#313131"));
            StopSpinner();

            CenterIconContainer.Visibility = Visibility.Collapsed;

            if (!string.IsNullOrEmpty(_currentVideoData.Thumbnail))
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(_currentVideoData.Thumbnail);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();

                    PreviewImage.Source = bmp;
                    PreviewImage.Visibility = Visibility.Visible;

                    PreviewImage.BeginAnimation(UIElement.OpacityProperty, null);
                    PreviewImage.Opacity = 0;

                    var fadeIn = new DoubleAnimation
                    {
                        From = 0.0,
                        To = 1.0,
                        Duration = TimeSpan.FromSeconds(0.4),
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };

                    PreviewImage.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                }
                catch { }
            }

            TitleTextBlock.Text = _currentVideoData.Title;
            AuthorTextBlock.Text = _currentVideoData.Uploader;
            DurationTextBlock.Text = TimeSpan.FromSeconds(_currentVideoData.Duration ?? 0).ToString(@"hh\:mm\:ss");

            RightDownloadPanel.Visibility = Visibility.Visible;
            PopulateFormats();
        }

        private void ResetDownloadUI()
        {
            // 1. ОТМЕНЯЕМ ВСЕ АКТИВНЫЕ ЗАГРУЗКИ
            foreach (var cts in _activeDownloads.Values)
            {
                cts.Cancel();
            }
            _activeDownloads.Clear(); // Очищаем словарь

            // 2. ОЧИЩАЕМ ВСЕ COMBOBOX'Ы
            VideoFormatCombo.ItemsSource = null;
            VideoQualityCombo.ItemsSource = null;
            VideoAudioTrackCombo.ItemsSource = null;

            AudioFormatCombo.ItemsSource = null;
            AudioQualityCombo.ItemsSource = null;
            AudioTrackCombo.ItemsSource = null;

            ThumbFormatCombo.ItemsSource = null;
            ThumbQualityCombo.ItemsSource = null;

            TranFormatCombo.ItemsSource = null;
            TranLanguageCombo.ItemsSource = null;

            SubFormatCombo.ItemsSource = null;
            SubLanguageCombo.ItemsSource = null;

            ResetProgressBar(VideoProgressBar, VideoProgressText);
            ResetProgressBar(AudioProgressBar, AudioProgressText);
            ResetProgressBar(ThumbProgressBar, ThumbProgressText);
            ResetProgressBar(TranProgressBar, TranProgressText);
            ResetProgressBar(SubProgressBar, SubProgressText);
        }

        private void ResetProgressBar(ProgressBar pBar, TextBlock pText)
        {
            UpdateCircularProgress(pBar, pText, 0);
            if (pBar.Template.FindName("ProgressPath", pBar) is System.Windows.Shapes.Path pPath)
            {
                pPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#34E5FF"));
            }
        }

        private void UpdateCircularProgress(ProgressBar pBar, TextBlock pText, double percentage)
        {
            pBar.Value = percentage;
            pText.Text = $"{percentage:F0}%";

            if (pBar.Template.FindName("ProgressPath", pBar) is System.Windows.Shapes.Path path)
            {
                // Если 0% или меньше — полностью очищаем (бар пустой)
                if (percentage <= 0)
                {
                    path.Data = Geometry.Empty;
                    return;
                }

                // Радиус нашего кольца (диаметр 88 / 2)
                double radius = 34;

                // Если 100% — рисуем просто идеальный круг
                if (percentage >= 100)
                {
                    path.Data = new EllipseGeometry(new Point(50, 50), radius, radius);
                    return;
                }

                // Вычисляем угол (от 0 до 360)
                double angle = (percentage / 100.0) * 360.0;
                double angleRad = angle * Math.PI / 180.0;

                // Стартовая точка всегда на 12 часах (X=50, Y=50-44=6)
                Point startPoint = new Point(50, 16);

                // Конечная точка дуги
                double x = 50 + radius * Math.Sin(angleRad);
                double y = 50 - radius * Math.Cos(angleRad);

                // Строим дугу
                PathFigure figure = new PathFigure
                {
                    StartPoint = startPoint,
                    Segments = new PathSegmentCollection
            {
                new ArcSegment
                {
                    Point = new Point(x, y),
                    Size = new Size(radius, radius),
                    IsLargeArc = percentage > 50, // Если больше 50%, рисуем длинную дугу
                    SweepDirection = SweepDirection.Clockwise,
                    IsStroked = true
                }
            },
                    IsClosed = false
                };

                PathGeometry geometry = new PathGeometry();
                geometry.Figures.Add(figure);
                path.Data = geometry;
            }
        }

        // ==========================================
        // ЛОГИКА КОМБОБОКСОВ (КАСКАДИРОВАНИЕ)
        // ==========================================
        private void PopulateFormats()
        {
            if (_currentVideoData == null) return;

            bool hasVideo = _currentVideoData.Formats.Any(f => f.VideoCodec != "none");
            VideoRow.Visibility = hasVideo ? Visibility.Visible : Visibility.Collapsed;

            bool hasAudio = _currentVideoData.Formats.Any(f => f.AudioCodec != "none");
            AudioRow.Visibility = hasAudio ? Visibility.Visible : Visibility.Collapsed;

            bool hasThumb = _currentVideoData.Thumbnails != null && _currentVideoData.Thumbnails.Any();
            ThumbRow.Visibility = hasThumb ? Visibility.Visible : Visibility.Collapsed;

            bool hasSubs = (_currentVideoData.Subtitles != null && _currentVideoData.Subtitles.Any()) ||
                           (_currentVideoData.AutomaticCaptions != null && _currentVideoData.AutomaticCaptions.Any());

            TranRow.Visibility = hasSubs ? Visibility.Visible : Visibility.Collapsed;
            SubRow.Visibility = hasSubs ? Visibility.Visible : Visibility.Collapsed;

            var extensions = FormatParser.GetVideoExtensions(_currentVideoData);
            VideoFormatCombo.ItemsSource = extensions;
            if (extensions.Any())
            {
                VideoFormatCombo.SelectedIndex = 0;
                UpdateVideoQualities();
            }

            var audioFormats = FormatParser.GetAudioFormats(_currentVideoData);
            AudioFormatCombo.ItemsSource = audioFormats;
            AudioFormatCombo.SelectedIndex = 0;
            UpdateAudioQualities();

            ThumbFormatCombo.ItemsSource = new List<string> { "JPG", "PNG" };
            ThumbFormatCombo.SelectedIndex = 0;

            var thumbnails = FormatParser.GetThumbnailOptions(_currentVideoData);
            ThumbQualityCombo.ItemsSource = thumbnails;
            if (thumbnails.Any()) ThumbQualityCombo.SelectedIndex = 0;

            TranFormatCombo.ItemsSource = new List<string> { "TXT", "MD", "DOCX", "PDF" };
            TranFormatCombo.SelectedIndex = 0;

            SubFormatCombo.ItemsSource = new List<string> { "SRT", "VTT", "ASS", "LRC" };
            SubFormatCombo.SelectedIndex = 0;

            var subtitleLangs = FormatParser.GetSubtitleLanguages(_currentVideoData);

            TranLanguageCombo.ItemsSource = subtitleLangs;
            if (subtitleLangs.Any()) TranLanguageCombo.SelectedIndex = 0;

            SubLanguageCombo.ItemsSource = subtitleLangs;
            if (subtitleLangs.Any()) SubLanguageCombo.SelectedIndex = 0;
        }

        private void VideoFormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateVideoQualities();
        }

        private void UpdateVideoQualities()
        {
            if (_currentVideoData == null || !(VideoFormatCombo.SelectedItem is string selectedExt)) return;

            var qualities = FormatParser.GetVideoQualities(_currentVideoData, selectedExt);
            VideoQualityCombo.ItemsSource = qualities;
            if (qualities.Any()) VideoQualityCombo.SelectedIndex = 0;

            var audioTracks = FormatParser.GetAudioTracks(_currentVideoData, includeNoAudio: true);
            VideoAudioTrackCombo.ItemsSource = audioTracks;

            int origIndex = audioTracks.FindIndex(x => x.IsOriginal);
            if (origIndex >= 0)
                VideoAudioTrackCombo.SelectedIndex = origIndex;
            else if (audioTracks.Count > 1)
                VideoAudioTrackCombo.SelectedIndex = 1; // Первая дорожка после "Без звука"
            else
                VideoAudioTrackCombo.SelectedIndex = 0;
        }

        private void AudioFormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateAudioQualities();
        }

        private void UpdateAudioQualities()
        {
            if (_currentVideoData == null || !(AudioFormatCombo.SelectedItem is string selectedFormat)) return;

            var qualities = FormatParser.GetAudioQualities(_currentVideoData, selectedFormat);
            AudioQualityCombo.ItemsSource = qualities;
            if (qualities.Any()) AudioQualityCombo.SelectedIndex = 0;

            var audioOptions = FormatParser.GetAudioTracks(_currentVideoData, includeNoAudio: false, selectedExt: selectedFormat);
            AudioTrackCombo.ItemsSource = audioOptions;

            int origIndex = audioOptions.FindIndex(x => x.IsOriginal);
            if (origIndex >= 0)
                AudioTrackCombo.SelectedIndex = origIndex;
            else if (audioOptions.Any())
                AudioTrackCombo.SelectedIndex = 0;
        }

        // ==========================================
        // СКАЧИВАНИЕ ВИДЕО И АУДИО
        // ==========================================
        private async void DownloadVideoButton_Click(object sender, RoutedEventArgs e)
        {
            var btn = (Button)sender;

            if (TryCancelDownload(btn)) return;

            if (!(VideoQualityCombo.SelectedItem is QualityOption selectedQuality)) return;
            var selectedAudio = VideoAudioTrackCombo.SelectedItem as AudioTrackOption;
            string formatString = "";

            if (selectedAudio != null && selectedAudio.IsNoAudio)
                formatString = selectedQuality.FormatId;
            else if (selectedAudio != null && !string.IsNullOrEmpty(selectedAudio.LanguageCode))
                formatString = $"{selectedQuality.FormatId}+ba[language^={selectedAudio.LanguageCode}]/ba";
            else
                formatString = $"{selectedQuality.FormatId}+ba/best";

            string safeTitle = FileHelper.SanitizeFileName(_currentVideoData?.Title ?? "video");
            string defaultFileName = $"{safeTitle}_{selectedQuality.DisplayName}.mp4";

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = defaultFileName,
                DefaultExt = ".mp4",
                Filter = "MP4 Video|*.mp4|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            await ExecuteWithProgressAsync(btn, VideoProgressBar, VideoProgressText, async (progress, token) =>
            {
                await _downloadService.DownloadMediaAsync(
                    url: _currentVideoData!.WebpageUrl,
                    formatString: formatString,
                    outputPath: saveFileDialog.FileName,
                    extractAudio: false,
                    customOptions: null,
                    progress: progress,
                    token: token);
            });
        }

        private async void DownloadAudioButton_Click(object sender, RoutedEventArgs e)
        {
            var btn = (Button)sender;

            if (TryCancelDownload(btn)) return;

            if (!(AudioQualityCombo.SelectedItem is QualityOption selectedQuality)) return;

            var selectedTrack = AudioTrackCombo.SelectedItem as AudioTrackOption;
            string selectedFormat = AudioFormatCombo.SelectedItem as string ?? "MP3";

            string formatString = selectedQuality.FormatId;
            if (selectedTrack != null && !string.IsNullOrEmpty(selectedTrack.LanguageCode))
                formatString = $"{selectedQuality.FormatId}/bestaudio[language^={selectedTrack.LanguageCode}]/bestaudio";

            string safeTitle = FileHelper.SanitizeFileName(_currentVideoData?.Title ?? "audio");
            string ext = selectedFormat == "MP3" ? ".mp3" : $".{selectedFormat.ToLower()}";
            string defaultFileName = $"{safeTitle}_{selectedQuality.Bitrate}kbps_{selectedTrack?.LanguageCode ?? "orig"}{ext}";

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = defaultFileName,
                DefaultExt = ext,
                Filter = $"{selectedFormat} Audio|*{ext}|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            var customOpts = new OptionSet { Format = formatString };
            if (selectedFormat == "MP3")
            {
                customOpts.ExtractAudio = true;
                customOpts.AudioFormat = AudioConversionFormat.Mp3;
            }

            await ExecuteWithProgressAsync(btn, AudioProgressBar, AudioProgressText, async (progress, token) =>
            {
                await _downloadService.DownloadMediaAsync(
                    url: _currentVideoData!.WebpageUrl,
                    formatString: formatString,
                    outputPath: saveFileDialog.FileName,
                    extractAudio: selectedFormat == "MP3",
                    customOptions: customOpts,
                    progress: progress,
                    token: token);
            });
        }

        private async void DownloadThumbButton_Click(object sender, RoutedEventArgs e)
        {
            var btn = (Button)sender;

            if (TryCancelDownload(btn)) return;

            if (!(ThumbQualityCombo.SelectedItem is ThumbnailOption selectedThumb)) return;

            string selectedFormat = ThumbFormatCombo.SelectedItem as string ?? "JPG";
            string ext = selectedFormat == "PNG" ? ".png" : ".jpg";
            string safeTitle = FileHelper.SanitizeFileName(_currentVideoData?.Title ?? "thumbnail");

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"{safeTitle}_{selectedThumb.DisplayName}{ext}",
                DefaultExt = ext,
                Filter = $"{selectedFormat} Image|*{ext}|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            await ExecuteWithProgressAsync(btn, ThumbProgressBar, ThumbProgressText, async (progress, token) =>
            {
                await _downloadService.DownloadImageAsync(
                    imageUrl: selectedThumb.Url,
                    outputPath: saveFileDialog.FileName,
                    format: selectedFormat,
                    progress: progress,
                    token: token);
            });
        }

        private async void DownloadTranButton_Click(object sender, RoutedEventArgs e)
        {
            var btn = (Button)sender;

            if (TryCancelDownload(btn)) return;

            if (!(TranLanguageCombo.SelectedItem is AudioTrackOption selectedLang)) return;

            string selectedFormat = TranFormatCombo.SelectedItem as string ?? "TXT";
            string safeTitle = FileHelper.SanitizeFileName(_currentVideoData?.Title ?? "transcript");

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"{safeTitle}_{selectedLang.LanguageCode}.{selectedFormat.ToLower()}",
                DefaultExt = $".{selectedFormat.ToLower()}",
                Filter = $"{selectedFormat} File|*.{selectedFormat.ToLower()}|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            await ExecuteWithProgressAsync(btn, TranProgressBar, TranProgressText, async (progress, token) =>
            {
                await _downloadService.DownloadSubsOrTranscriptAsync(
                    url: _currentVideoData!.WebpageUrl,
                    langCode: selectedLang.LanguageCode,
                    selectedFormat: selectedFormat,
                    outputPath: saveFileDialog.FileName,
                    isTranscript: true,
                    langDisplayName: selectedLang.DisplayName,
                    progress: progress,
                    token: token);
            });
        }

        private async void DownloadSubButton_Click(object sender, RoutedEventArgs e)
        {
            var btn = (Button)sender;

            if (TryCancelDownload(btn)) return;

            if (!(TranLanguageCombo.SelectedItem is AudioTrackOption selectedLang)) return;

            string selectedFormat = SubFormatCombo.SelectedItem as string ?? "SRT";
            string safeTitle = FileHelper.SanitizeFileName(_currentVideoData?.Title ?? "subtitles");

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"{safeTitle}_{selectedLang.LanguageCode}.{selectedFormat.ToLower()}",
                DefaultExt = $".{selectedFormat.ToLower()}",
                Filter = $"{selectedFormat} Subtitle|*.{selectedFormat.ToLower()}|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            await ExecuteWithProgressAsync(btn, SubProgressBar, SubProgressText, async (progress, token) =>
            {
                await _downloadService.DownloadSubsOrTranscriptAsync(
                    url: _currentVideoData!.WebpageUrl,
                    langCode: selectedLang.LanguageCode,
                    selectedFormat: selectedFormat,
                    outputPath: saveFileDialog.FileName,
                    isTranscript: false,
                    langDisplayName: selectedLang.DisplayName,
                    progress: progress,
                    token: token);
            });
        }

        private bool TryCancelDownload(Button btn)
        {
            if (_activeDownloads.TryGetValue(btn, out var existingCts))
            {
                existingCts.Cancel();
                return true;
            }
            return false;
        }

        private async Task ExecuteWithProgressAsync(
         Button btn,
         ProgressBar pBar,
         TextBlock pText,
         Func<IProgress<double>, CancellationToken, Task> downloadLogic,
         string? tempDir = null)
        {
            if (_activeDownloads.TryGetValue(btn, out var existingCts))
            {
                existingCts.Cancel();
                return;
            }

            var cts = new CancellationTokenSource();
            _activeDownloads[btn] = cts;

            object originalContent = btn.Content;
            Geometry? originalData = (btn.Content as System.Windows.Shapes.Path)?.Data;

            try
            {
                if (btn.Content is System.Windows.Shapes.Path pathIcon)
                    pathIcon.Data = Geometry.Parse("M16.4131 0.00488281C25.0587 0.223981 32 7.30155 32 16L31.9951 16.4131C31.776 25.0587 24.6984 32 16 32L15.5869 31.9951C7.07854 31.7795 0.220502 24.9215 0.00488281 16.4131L0 16C0 7.16344 7.16344 0 16 0L16.4131 0.00488281ZM16 3C8.8203 3 3 8.8203 3 16C3 23.1797 8.8203 29 16 29C23.1797 29 29 23.1797 29 16C29 8.8203 23.1797 3 16 3ZM23 13C24.6569 13 26 14.3431 26 16C26 17.6569 24.6569 19 23 19H9C7.34315 19 6 17.6569 6 16C6 14.3431 7.34315 13 9 13H23Z");

                UpdateCircularProgress(pBar, pText, 0);
                if (pBar.Template.FindName("ProgressPath", pBar) is System.Windows.Shapes.Path pPath)
                    pPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#34E5FF"));

                double maxPercent = 0;
                var progress = new Progress<double>(p =>
                {
                    if (cts.IsCancellationRequested) return;

                    if (p > maxPercent) maxPercent = p;
                    if (maxPercent > 99) maxPercent = 99;

                    UpdateCircularProgress(pBar, pText, maxPercent);
                });

                await downloadLogic(progress, cts.Token);

                UpdateCircularProgress(pBar, pText, 100);
                if (pBar.Template.FindName("ProgressPath", pBar) is System.Windows.Shapes.Path successPath)
                    successPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#06BA63"));
            }
            catch (OperationCanceledException)
            {
                UpdateCircularProgress(pBar, pText, 0);
                if (pBar.Template.FindName("ProgressPath", pBar) is System.Windows.Shapes.Path cancelPath)
                    cancelPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#34E5FF"));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
                pText.Text = "Сбой";
                if (pBar.Template.FindName("ProgressPath", pBar) is System.Windows.Shapes.Path errorPath)
                    errorPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DB504A"));
            }
            finally
            {
                _activeDownloads.Remove(btn);
                cts.Dispose();

                if (btn.Content is System.Windows.Shapes.Path pathIconReset)
                    pathIconReset.Data = originalData;

                if (tempDir != null)
                {
                    try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
                }
            }
        }

        private void SearchBorder_PreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!(e.OriginalSource is Button || (e.OriginalSource is System.Windows.Shapes.Path path && path.Parent is Button)))
            {
                UrlTextBox.Focus();
            }
        }

        private void UrlTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            PlaceholderText.Visibility = Visibility.Collapsed;
        }

        private void UrlTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(UrlTextBox.Text))
            {
                PlaceholderText.Visibility = Visibility.Visible;
            }
        }

        private void UrlTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (e.Changes.Any(c => c.AddedLength > 5))
            {
                UrlTextBox.CaretIndex = 0;
            }
        }

        private void LinkTelegram_Click(object sender, RoutedEventArgs e)
            {
                OpenUrl("https://t.me/wayvowav");
            }

            private void LinkGitHub_Click(object sender, RoutedEventArgs e)
            {
                OpenUrl("https://github.com/WayVo");
            }

            private void HelpButton_Click(object sender, RoutedEventArgs e)
            {
                var helpWindow = new HelpWindow();

                helpWindow.Owner = this;
                helpWindow.ShowDialog();
            }

            private void OpenUrl(string url)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось открыть ссылку: {ex.Message}");
                }
            }

        private void LogoButton_MouseDown(object sender, MouseButtonEventArgs e)
        {
            Random rnd = new Random();
            double randomAngle = rnd.Next(-10, 11);

            var durationDown = TimeSpan.FromMilliseconds(50);

            LogoSquash.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.8, durationDown));
            LogoSquash.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.7, durationDown));
            LogoTilt.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(randomAngle, durationDown));

            if (!_isEasterEggActivated)
            {
                _logoClickCount++;

                if (_logoClickCount >= 26)
                {
                    _isEasterEggActivated = true;
                    ActivateEasterEgg();
                }
            }
        }

        private void LogoButton_MouseUp(object sender, MouseEventArgs e)
        {
            var durationUp = TimeSpan.FromMilliseconds(200);
            var easeBack = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 };

            LogoSquash.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, durationUp) { EasingFunction = easeBack });
            LogoSquash.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, durationUp) { EasingFunction = easeBack });
            LogoTilt.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, durationUp) { EasingFunction = easeBack });
        }

        private void ActivateEasterEgg()
        {
            LogoText.Text = "GrabSter";

            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(150));
            fadeOut.Completed += (s, a) =>
            {
                LogoImage.Source = (DrawingImage)FindResource("GrabsterIcon");

                var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150));
                LogoImage.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            };

            LogoImage.BeginAnimation(UIElement.OpacityProperty, fadeOut);

            LogoText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFAEE5"));
        }

        private void FadeTo(UIElement element, double targetOpacity)
        {
            var anim = new DoubleAnimation
            {
                To = targetOpacity,
                Duration = TimeSpan.FromMilliseconds(100),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.HoldEnd
            };
            element.BeginAnimation(UIElement.OpacityProperty, anim);
        }

        private void CenterIconContainer_MouseEnter(object sender, MouseEventArgs e)
        {
            if (SmileyContainer.Visibility == Visibility.Visible)
            {
                FadeTo(SmileyNormal, 0);
                FadeTo(SmileyHover, 1);
            }
            else if (ErrorContainer.Visibility == Visibility.Visible)
            {
                FadeTo(ErrorNormal, 0);
                FadeTo(ErrorHover, 1);
            }
        }

        private void CenterIconContainer_MouseLeave(object sender, MouseEventArgs e)
        {
            if (SmileyContainer.Visibility == Visibility.Visible)
            {
                FadeTo(SmileyNormal, 1);
                FadeTo(SmileyHover, 0);
            }
            else if (ErrorContainer.Visibility == Visibility.Visible)
            {
                FadeTo(ErrorNormal, 1);
                FadeTo(ErrorHover, 0);
            }
        }



        private void Button_Click(object sender, RoutedEventArgs e)
        {

        }

        private void LogoButton_Click(object sender, RoutedEventArgs e)
        {
            _currentVideoData = null;

            UrlTextBox.Text = "";

            UrlTextBox.Focus();

            ResetDownloadUI();

            ShowEmptyState();
        }
    }
}