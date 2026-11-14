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
using Xceed.Words.NET;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;

namespace YoutubeVideoGrabber
{
    public partial class MainWindow : Window
    {
        private readonly YoutubeDL _ytdl;
        private VideoData? _currentVideoData;

        private List<QualityOption> _allVideoQualities = new();
        private List<AudioTrackOption> _allAudioTracks = new();

        private CancellationTokenSource? _cts;
        private bool _isDownloading = false;

        public MainWindow()
        {
            InitializeComponent();

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _ytdl = new YoutubeDL
            {
                YoutubeDLPath = Path.Combine(baseDir, "tools", "yt-dlp.exe"),
                FFmpegPath = Path.Combine(baseDir, "tools", "ffmpeg.exe"),
                OutputFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
            };

            ShowEmptyState();
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            UrlTextBox.Focus();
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
                MessageBox.Show("Пожалуйста, вставьте ссылку на видео.");
                return;
            }

            try
            {
                ResetDownloadUI();
                ShowLoadingState();

                var info = await _ytdl.RunVideoDataFetch(url);

                if (!info.Success)
                {
                    ShowErrorState("Не удалось найти видео");
                    return;
                }

                _currentVideoData = info.Data;
                ShowLoadedState();
            }
            catch (Exception ex)
            {
                ShowErrorState("Произошла ошибка при загрузке");
                MessageBox.Show($"Ошибка при поиске: {ex.Message}");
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

            PreviewImage.BeginAnimation(UIElement.OpacityProperty, null); // Сброс анимации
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

            TitleTextBlock.Text = "Начните поиск YouTube видео";
            AuthorTextBlock.Text = "Вставьте ссылку на видео в текстовое поле";
            AuthorTextBlock.Foreground = Brushes.White;
            DurationTextBlock.Text = "также можно скачать аудио и обложку";
            DurationTextBlock.Foreground = Brushes.Gray;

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

            TitleTextBlock.Text = "Загрузка...";
            AuthorTextBlock.Text = "...";
            AuthorTextBlock.Foreground = Brushes.Gray;
            DurationTextBlock.Text = "...";
            DurationTextBlock.Foreground = Brushes.Gray;

            RightDownloadPanel.Visibility = Visibility.Collapsed;
        }

        private void ShowErrorState(string errorMessage = "Ошибка загрузки")
        {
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

            TitleTextBlock.Text = errorMessage;
            AuthorTextBlock.Text = "";
            DurationTextBlock.Text = "";

            RightDownloadPanel.Visibility = Visibility.Collapsed;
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
            AuthorTextBlock.Foreground = Brushes.Gray;
            DurationTextBlock.Text = TimeSpan.FromSeconds(_currentVideoData.Duration ?? 0).ToString(@"hh\:mm\:ss");
            DurationTextBlock.Foreground = Brushes.Gray;

            RightDownloadPanel.Visibility = Visibility.Visible;
            PopulateFormats();
        }

        private void ResetDownloadUI()
        {
            // На всякий случай сбрасываем флаг, если загрузка зависла
            _isDownloading = false;
            _cts?.Dispose();
            _cts = null;

            // Очищаем ComboBox'ы видео
            VideoFormatCombo.ItemsSource = null;
            VideoQualityCombo.ItemsSource = null;
            VideoAudioTrackCombo.ItemsSource = null;

            // Очищаем ComboBox'ы аудио
            AudioQualityCombo.ItemsSource = null;
            AudioTrackCombo.ItemsSource = null;

            // Сбрасываем все прогресс-бары и текст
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
                pPath.Stroke = Brushes.DeepSkyBlue; // Возвращаем стандартный голубой цвет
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

            // 1. Все доступные форматы видео (уникальные расширения)
            var uniqueExtensions = _currentVideoData.Formats
                .Where(f => f.VideoCodec != "none")
                .Select(f => f.Extension)
                .Distinct()
                .ToList();

            // Сортируем так, чтобы mp4 был первым (по умолчанию)
            uniqueExtensions = uniqueExtensions.OrderByDescending(ext => ext == "mp4").ToList();

            VideoFormatCombo.ItemsSource = uniqueExtensions;

            // Выбираем первый (mp4), это вызовет событие SelectionChanged
            if (uniqueExtensions.Any())
            {
                VideoFormatCombo.SelectedIndex = 0;
                VideoFormatCombo_SelectionChanged(null, null);
            }

            // 1. Форматы аудио (всегда ставим MP3 первым)
            var audioFormats = new List<string> { "MP3" };

            // Берем ТОЛЬКО аудиопотоки. Проверяем, что видеокодека нет вообще.
            var nativeFormats = _currentVideoData.Formats
                .Where(f => f.AudioCodec != "none" &&
                           (f.VideoCodec == "none" || string.IsNullOrEmpty(f.VideoCodec)))
                .Select(f =>
                {
                    // Если расширение mp4, но это аудио — для пользователя это M4A
                    string ext = f.Extension.ToUpper();
                    if (ext == "MP4") ext = "M4A";
                    return ext;
                })
                .Distinct()
                .ToList();

            audioFormats.AddRange(nativeFormats);
            AudioFormatCombo.ItemsSource = audioFormats;
            AudioFormatCombo.SelectedIndex = 0; // MP3 по умолчанию

            AudioFormatCombo_SelectionChanged(null, null);

            // --- НАСТРОЙКА ОБЛОЖКИ ---

            // 1. Форматы обложки (YouTube отдает JPG и WebP, но мы дадим выбор)
            ThumbFormatCombo.ItemsSource = new List<string> { "JPG", "PNG" };
            ThumbFormatCombo.SelectedIndex = 0; // По умолчанию JPG

            // 2. Разрешения (берем из метаданных, убираем дубликаты и сортируем от лучшего к худшему)
            if (_currentVideoData.Thumbnails != null && _currentVideoData.Thumbnails.Any())
            {
                var thumbnails = _currentVideoData.Thumbnails
                    .Where(t => t.Width.HasValue && t.Height.HasValue)
                    .GroupBy(t => new { t.Width, t.Height })
                    .Select(g => g.First())
                    .OrderByDescending(t => t.Width)
                    .Select(t => new ThumbnailOption
                    {
                        Url = t.Url,
                        Width = t.Width!.Value,
                        Height = t.Height!.Value
                    })
                    .ToList();

                ThumbQualityCombo.ItemsSource = thumbnails;
                ThumbQualityCombo.SelectedIndex = 0; // Лучшее разрешение по умолчанию
            }

            // --- НАСТРОЙКА ТРАНСКРИПЦИИ ---

            // 1. Форматы файлов
            TranFormatCombo.ItemsSource = new List<string> { "TXT", "MD", "DOCX", "PDF" };
            TranFormatCombo.SelectedIndex = 0; // TXT по умолчанию

            // 2. Языки субтитров (ищем в ручных и автоматических субтитрах)
            var availableLangs = new List<AudioTrackOption>();
            if (_currentVideoData.Subtitles != null)
            {
                foreach (var sub in _currentVideoData.Subtitles)
                    availableLangs.Add(new AudioTrackOption { LanguageCode = sub.Key, DisplayName = sub.Key.ToUpper() });
            }
            if (_currentVideoData.AutomaticCaptions != null)
            {
                foreach (var sub in _currentVideoData.AutomaticCaptions)
                {
                    if (!availableLangs.Any(x => x.LanguageCode == sub.Key)) // Чтобы не дублировать
                        availableLangs.Add(new AudioTrackOption { LanguageCode = sub.Key, DisplayName = $"{sub.Key.ToUpper()} (Авто)" });
                }
            }

            TranLanguageCombo.ItemsSource = availableLangs;
            if (availableLangs.Any())
            {
                // Ищем оригинальный язык (обычно это первый в списке или совпадает с языком видео)
                var origLang = availableLangs.FirstOrDefault(x => x.LanguageCode == "en" || x.LanguageCode == "ru") ?? availableLangs.First();
                TranLanguageCombo.SelectedItem = origLang;
            }

            // --- НАСТРОЙКА СУБТИТРОВ ---

            // 1. Форматы субтитров
            SubFormatCombo.ItemsSource = new List<string> { "SRT", "VTT", "ASS", "LRC" };
            SubFormatCombo.SelectedIndex = 0; // SRT по умолчанию

            // 2. Языки субтитров (используем ту же логику сбора, что и для транскрипции)
            var subtitleLangs = new List<AudioTrackOption>();
            if (_currentVideoData.Subtitles != null)
            {
                foreach (var sub in _currentVideoData.Subtitles)
                    subtitleLangs.Add(new AudioTrackOption { LanguageCode = sub.Key, DisplayName = sub.Key.ToUpper() });
            }
            if (_currentVideoData.AutomaticCaptions != null)
            {
                foreach (var sub in _currentVideoData.AutomaticCaptions)
                {
                    if (!subtitleLangs.Any(x => x.LanguageCode == sub.Key))
                        subtitleLangs.Add(new AudioTrackOption { LanguageCode = sub.Key, DisplayName = $"{sub.Key.ToUpper()} (Авто)" });
                }
            }

            SubLanguageCombo.ItemsSource = subtitleLangs;
            if (subtitleLangs.Any())
            {
                // Ищем оригинальный язык или ставим первый доступный
                var origSubLang = subtitleLangs.FirstOrDefault(x => x.LanguageCode == "en" || x.LanguageCode == "ru") ?? subtitleLangs.First();
                SubLanguageCombo.SelectedItem = origSubLang;
            }
        }

        private void VideoFormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_currentVideoData == null || !(VideoFormatCombo.SelectedItem is string selectedExt)) return;

            // 2. Все доступные разрешения для выбранного формата (без повторений)
            var uniqueHeights = _currentVideoData.Formats
                .Where(f => f.VideoCodec != "none" && f.Extension == selectedExt && f.Height.HasValue)
                .GroupBy(f => f.Height!.Value) // Группируем, чтобы убрать дубликаты (например, avc1 и vp9 в одном разрешении)
                .Select(g => g.First())        // Берем первый попавшийся формат для этого разрешения
                .OrderByDescending(f => f.Height!.Value) // Сортируем от лучшего к худшему
                .Select(f => new QualityOption
                {
                    FormatId = f.FormatId,
                    Height = f.Height!.Value,
                    Extension = f.Extension,
                    DisplayName = $"{f.Height}p"
                })
                .ToList();

            VideoQualityCombo.ItemsSource = uniqueHeights;

            // 4. По умолчанию выбираем лучшее качество (первый элемент)
            if (uniqueHeights.Any())
                VideoQualityCombo.SelectedIndex = 0;

            // 3. Все доступные аудиодорожки (уникальные языки)
            // 3. Все доступные аудиодорожки (уникальные языки)
            var uniqueAudioLangs = _currentVideoData.Formats
                .Where(f => f.AudioCodec != "none")
                .GroupBy(f => f.Language ?? "orig")
                .Select(g => new
                {
                    Lang = g.Key,
                    // Проверяем, есть ли среди форматов этого языка пометка "original"
                    IsOriginal = g.Any(x => x.FormatNote?.ToLower().Contains("original") == true) || g.Key == "orig"
                })
                .ToList();

            var audioOptions = new List<AudioTrackOption>();

            foreach (var track in uniqueAudioLangs)
            {
                string display = track.Lang.ToUpper();
                if (track.IsOriginal) display += " (Ориг.)";

                audioOptions.Add(new AudioTrackOption
                {
                    LanguageCode = track.Lang,
                    DisplayName = display,
                    IsOriginal = track.IsOriginal // <--- Передаем флаг
                });
            }

            // Добавляем опцию "Без звука" в начало списка
            var finalAudioOptions = new List<AudioTrackOption>
{
    new AudioTrackOption { IsNoAudio = true, DisplayName = "Без звука" }
};
            finalAudioOptions.AddRange(audioOptions);

            VideoAudioTrackCombo.ItemsSource = finalAudioOptions;

            // === УМНОЕ ВЫДЕЛЕНИЕ ПО УМОЛЧАНИЮ ===
            // Ищем индекс оригинальной дорожки
            int originalIndex = finalAudioOptions.FindIndex(x => x.IsOriginal);

            if (originalIndex >= 0)
            {
                // Если оригинал найден — выбираем его
                VideoAudioTrackCombo.SelectedIndex = originalIndex;
            }
            else if (finalAudioOptions.Count > 1)
            {
                // Если оригинала нет (редкость), берем первую аудиодорожку (индекс 1, т.к. 0 - это "Без звука")
                VideoAudioTrackCombo.SelectedIndex = 1;
            }
            else
            {
                // Если аудио вообще нет, выбираем "Без звука"
                VideoAudioTrackCombo.SelectedIndex = 0;
            }
        }

        private void AudioFormatCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_currentVideoData == null || !(AudioFormatCombo.SelectedItem is string selectedFormat)) return;

            // Если выбран MP3, то качать мы будем m4a (или webm), так как нативного mp3 нет.
            // Мы ищем лучший источник звука.
            string sourceExtFilter = selectedFormat == "MP3" ? "m4a" : selectedFormat.ToLower();

            // Если m4a нет, берем то, что есть
            var availableAudio = _currentVideoData.Formats.Where(f => f.AudioCodec != "none").ToList();
            if (sourceExtFilter == "m4a" && !availableAudio.Any(x => x.Extension == "m4a"))
            {
                sourceExtFilter = availableAudio.FirstOrDefault()?.Extension ?? "m4a";
            }

            // 2. Качества (битрейты) для выбранного формата
            var qualities = availableAudio
                .Where(f => f.Extension == sourceExtFilter && f.AudioBitrate.HasValue)
                .GroupBy(f => Math.Round(f.AudioBitrate!.Value)) // Группируем по округленному значению
                .Select(g => g.First())
                .OrderByDescending(f => f.AudioBitrate!.Value)
                .Select(f => new QualityOption
                {
                    FormatId = f.FormatId,
                    Bitrate = (int)Math.Round(f.AudioBitrate!.Value), // <--- ОКРУГЛЯЕМ
                    DisplayName = $"{(int)Math.Round(f.AudioBitrate!.Value)}kbps" // <--- ОКРУГЛЯЕМ
                })
                .ToList();

            AudioQualityCombo.ItemsSource = qualities;
            if (qualities.Any()) AudioQualityCombo.SelectedIndex = 0; // Лучшее качество по умолчанию

            // 3. Аудиодорожки (языки) для выбранного формата
            var uniqueLangs = availableAudio
                .Where(f => f.Extension == sourceExtFilter)
                .GroupBy(f => f.Language ?? "orig")
                .Select(g => new
                {
                    Lang = g.Key,
                    IsOriginal = g.Any(x => x.FormatNote?.ToLower().Contains("original") == true) || g.Key == "orig"
                })
                .ToList();

            var audioOptions = new List<AudioTrackOption>();
            foreach (var track in uniqueLangs)
            {
                string display = track.Lang.ToUpper();
                if (track.IsOriginal) display += " (Ориг.)";

                audioOptions.Add(new AudioTrackOption
                {
                    LanguageCode = track.Lang,
                    DisplayName = display,
                    IsOriginal = track.IsOriginal
                });
            }

            AudioTrackCombo.ItemsSource = audioOptions;

            // 4. Выделяем оригинальную дорожку по умолчанию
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
            if (_isDownloading)
            {
                _cts?.Cancel();
                return;
            }

            // Получаем выбранные параметры
            if (!(VideoQualityCombo.SelectedItem is QualityOption selectedQuality)) return;
            var selectedAudio = VideoAudioTrackCombo.SelectedItem as AudioTrackOption;

            string formatString;
            string audioSuffix;

            if (selectedAudio != null && selectedAudio.IsNoAudio)
            {
                // Скачиваем только видео
                formatString = selectedQuality.FormatId;
                audioSuffix = "noaudio";
            }
            else if (selectedAudio != null && !string.IsNullOrEmpty(selectedAudio.LanguageCode))
            {
                // Скачиваем видео + аудио на нужном языке (с откатом на лучшее, если языка нет)
                formatString = $"{selectedQuality.FormatId}+bestaudio[language^={selectedAudio.LanguageCode}]/bestaudio";
                audioSuffix = selectedAudio.LanguageCode.ToLower();
            }
            else
            {
                // Дефолтный вариант (видео + лучшее аудио)
                formatString = $"{selectedQuality.FormatId}+bestaudio/best";
                audioSuffix = "default";
            }

            // === ФОРМИРОВАНИЕ ИМЕНИ ФАЙЛА ===
            // Берем название видео, чистим его от запрещенных символов
            string safeTitle = SanitizeFileName(_currentVideoData?.Title ?? "video");

            // Собираем финальное имя: Название_1080p_en.mp4
            string defaultFileName = $"{safeTitle}_{selectedQuality.Height}p_{audioSuffix}.mp4";

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = defaultFileName, // Подставляем наше красивое имя
                DefaultExt = ".mp4",
                Filter = "MP4 Video|*.mp4|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            await DownloadMediaAsync(formatString, saveFileDialog.FileName,
                VideoProgressBar, VideoProgressText, (Button)sender, extractAudio: false);
        }


        private async void DownloadAudioButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isDownloading) { _cts?.Cancel(); return; }

            if (!(AudioQualityCombo.SelectedItem is QualityOption selectedQuality)) return;
            var selectedTrack = AudioTrackCombo.SelectedItem as AudioTrackOption;
            string selectedFormat = AudioFormatCombo.SelectedItem as string ?? "MP3";

            string formatString = selectedQuality.FormatId;
            if (selectedTrack != null && !string.IsNullOrEmpty(selectedTrack.LanguageCode))
            {
                formatString = $"{selectedQuality.FormatId}/bestaudio[language^={selectedTrack.LanguageCode}]/bestaudio";
            }

            string langSuffix = selectedTrack?.LanguageCode.ToLower() ?? "orig";
            string safeTitle = SanitizeFileName(_currentVideoData?.Title ?? "audio");

            // ПУНКТ 4: Добавляем битрейт в имя файла
            string bitrateSuffix = selectedQuality.Bitrate.HasValue ? $"{selectedQuality.Bitrate}kbps_" : "";

            string fileExt = selectedFormat == "MP3" ? ".mp3" : $".{selectedFormat.ToLower()}";
            string defaultFileName = $"{safeTitle}_{bitrateSuffix}{langSuffix}{fileExt}";

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = defaultFileName,
                DefaultExt = fileExt,
                Filter = $"{selectedFormat} Audio|*{fileExt}|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            // ПУНКТ 2: НЕ задаем Output здесь. Пусть ExecuteDownloadAsync сам разбирается с Temp.
            var customOpts = new OptionSet { Format = formatString };

            if (selectedFormat == "MP3")
            {
                customOpts.ExtractAudio = true;
                customOpts.AudioFormat = AudioConversionFormat.Mp3;
            }

            await DownloadMediaAsync(formatString, saveFileDialog.FileName,
                AudioProgressBar, AudioProgressText, (Button)sender,
                extractAudio: selectedFormat == "MP3",
                customOptions: customOpts);
        }

        private async void DownloadThumbButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isDownloading) { _cts?.Cancel(); return; }
            if (!(ThumbQualityCombo.SelectedItem is ThumbnailOption selectedThumb)) return;

            string selectedFormat = ThumbFormatCombo.SelectedItem as string ?? "JPG";
            string ext = selectedFormat == "PNG" ? ".png" : ".jpg";

            // Пункт 4: Добавляем разрешение в название файла
            string safeTitle = SanitizeFileName(_currentVideoData?.Title ?? "thumbnail");
            string defaultFileName = $"{safeTitle}_{selectedThumb.DisplayName}{ext}";

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = defaultFileName,
                DefaultExt = ext,
                Filter = $"{selectedFormat} Image|*{ext}|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            await DownloadImageAsync(selectedThumb.Url, saveFileDialog.FileName, selectedFormat,
                ThumbProgressBar, ThumbProgressText, (Button)sender);
        }


        private async void DownloadSubButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isDownloading)
            {
                _cts?.Cancel();
                return;
            }

            if (!(SubLanguageCombo.SelectedItem is AudioTrackOption selectedLang)) return;

            string selectedFormat = SubFormatCombo.SelectedItem as string ?? "SRT";
            string langCode = selectedLang.LanguageCode;
            string ext = selectedFormat.ToLower();

            string safeTitle = SanitizeFileName(_currentVideoData?.Title ?? "subtitles");
            string defaultFileName = $"{safeTitle}_{langCode}.{ext}";

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = defaultFileName,
                DefaultExt = $".{ext}",
                Filter = $"{selectedFormat} Subtitle|*.{ext}|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            string tempDir = Path.Combine(Path.GetTempPath(), "YourCrab_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            var btn = (Button)sender;
            Geometry? originalData = (btn.Content as System.Windows.Shapes.Path)?.Data;

            try
            {
                _isDownloading = true;
                _cts = new CancellationTokenSource();

                // 1. Меняем иконку на отмену
                if (btn.Content is System.Windows.Shapes.Path pathIcon)
                    pathIcon.Data = Geometry.Parse("M16.4131 0.00488281C25.0587 0.223981 32 7.30155 32 16L31.9951 16.4131C31.776 25.0587 24.6984 32 16 32L15.5869 31.9951C7.07854 31.7795 0.220502 24.9215 0.00488281 16.4131L0 16C0 7.16344 7.16344 0 16 0L16.4131 0.00488281ZM16 3C8.8203 3 3 8.8203 3 16C3 23.1797 8.8203 29 16 29C23.1797 29 29 23.1797 29 16C29 8.8203 23.1797 3 16 3ZM23 13C24.6569 13 26 14.3431 26 16C26 17.6569 24.6569 19 23 19H9C7.34315 19 6 17.6569 6 16C6 14.3431 7.34315 13 9 13H23Z");

                UpdateCircularProgress(SubProgressBar, SubProgressText, 0);

                // 2. Настраиваем yt-dlp на скачивание и конвертацию
                var opts = new OptionSet
                {
                    SkipDownload = true,
                    WriteSubs = true,
                    WriteAutoSubs = true,
                    ConvertSubs = ext, // FFmpeg сконвертирует в нужный формат
                    Output = Path.Combine(tempDir, "%(id)s.%(ext)s")
                };
                opts.AddCustomOption("--sub-langs", langCode);

                // 3. Скачиваем
                var res = await _ytdl.RunVideoDownload(_currentVideoData!.WebpageUrl,
                    overrideOptions: opts, ct: _cts.Token);

                // Ищем скачанный файл (yt-dlp сохранит его с нужным расширением)
                var subtitleFile = Directory.GetFiles(tempDir, $"*.{ext}").FirstOrDefault();

                if (subtitleFile != null)
                {
                    string content = await File.ReadAllTextAsync(subtitleFile);

                    // 4. Добавляем информацию о языке в начало файла
                    // Для SRT и VTT это может быть просто комментарий, плееры его проигнорируют
                    string header = $"[Language: {selectedLang.DisplayName} ({langCode})]\n\n";
                    string finalContent = header + content;

                    // Сохраняем финальный файл
                    await File.WriteAllTextAsync(saveFileDialog.FileName, finalContent, System.Text.Encoding.UTF8);

                    // 5. Успешное завершение
                    UpdateCircularProgress(SubProgressBar, SubProgressText, 100);
                    if (SubProgressBar.Template.FindName("ProgressPath", SubProgressBar) is System.Windows.Shapes.Path pPath)
                        pPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#06BA63"));
                }
                else
                {
                    string errLog = string.Join("\n", res.ErrorOutput ?? Array.Empty<string>());
                    MessageBox.Show($"Файл субтитров не создан.\nЛог: {errLog}", "Ошибка");
                    SubProgressText.Text = "Ошибка";
                }
            }
            catch (OperationCanceledException)
            {
                // Обработка отмены
                UpdateCircularProgress(SubProgressBar, SubProgressText, 0);
                if (SubProgressBar.Template.FindName("ProgressPath", SubProgressBar) is System.Windows.Shapes.Path pPath)
                    pPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#34E5FF"));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Исключение: {ex.Message}");
                SubProgressText.Text = "Сбой";
                if (SubProgressBar.Template.FindName("ProgressPath", SubProgressBar) is System.Windows.Shapes.Path pPath)
                    pPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DB504A"));
            }
            finally
            {
                // Возврат в исходное состояние
                _isDownloading = false;
                _cts?.Dispose();
                _cts = null;
                try { Directory.Delete(tempDir, true); } catch { }

                if (btn.Content is System.Windows.Shapes.Path pathIconReset)
                    pathIconReset.Data = originalData;
            }
        }

        private async void DownloadTranButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isDownloading)
            {
                _cts?.Cancel();
                return;
            }

            if (!(TranLanguageCombo.SelectedItem is AudioTrackOption selectedLang)) return;

            string selectedFormat = TranFormatCombo.SelectedItem as string ?? "TXT";
            string langCode = selectedLang.LanguageCode;

            string safeTitle = SanitizeFileName(_currentVideoData?.Title ?? "transcript");
            string defaultFileName = $"{safeTitle}_{langCode}.{selectedFormat.ToLower()}";

            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = defaultFileName,
                DefaultExt = $".{selectedFormat.ToLower()}",
                Filter = $"{selectedFormat} File|*.{selectedFormat.ToLower()}|All Files|*.*"
            };

            if (saveFileDialog.ShowDialog() != true) return;

            string tempDir = Path.Combine(Path.GetTempPath(), "YourCrab_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            // СОХРАНЯЕМ ВИД КНОПКИ ДЛЯ ВОЗВРАТА
            var btn = (Button)sender;
            object originalContent = btn.Content;
            Geometry? originalData = (btn.Content as System.Windows.Shapes.Path)?.Data;

            try
            {
                _isDownloading = true;
                _cts = new CancellationTokenSource();

                // 1. МЕНЯЕМ ИКОНКУ НА ОТМЕНУ
                if (btn.Content is System.Windows.Shapes.Path pathIcon)
                    pathIcon.Data = Geometry.Parse("M16.4131 0.00488281C25.0587 0.223981 32 7.30155 32 16L31.9951 16.4131C31.776 25.0587 24.6984 32 16 32L15.5869 31.9951C7.07854 31.7795 0.220502 24.9215 0.00488281 16.4131L0 16C0 7.16344 7.16344 0 16 0L16.4131 0.00488281ZM16 3C8.8203 3 3 8.8203 3 16C3 23.1797 8.8203 29 16 29C23.1797 29 29 23.1797 29 16C29 8.8203 23.1797 3 16 3ZM23 13C24.6569 13 26 14.3431 26 16C26 17.6569 24.6569 19 23 19H9C7.34315 19 6 17.6569 6 16C6 14.3431 7.34315 13 9 13H23Z"); // Вставьте ваш SVG отмены

                UpdateCircularProgress(TranProgressBar, TranProgressText, 0);

                var opts = new OptionSet
                {
                    SkipDownload = true,
                    WriteSubs = true,
                    WriteAutoSubs = true,
                    Output = Path.Combine(tempDir, "%(id)s.%(ext)s")
                };
                opts.AddCustomOption("--sub-langs", langCode);

                // 2. ПЕРЕДАЕМ ТОКЕН ОТМЕНЫ
                var res = await _ytdl.RunVideoDownload(_currentVideoData!.WebpageUrl,
                    overrideOptions: opts, ct: _cts.Token);

                var subtitleFile = Directory.GetFiles(tempDir)
                    .FirstOrDefault(f => f.EndsWith(".srt") || f.EndsWith(".vtt"));

                if (subtitleFile != null)
                {
                    string content = await File.ReadAllTextAsync(subtitleFile);
                    string cleanText = ConvertSubtitleToTxt(content);
                    string finalText = $"Язык транскрипции: {selectedLang.DisplayName} ({langCode})\n\n" + cleanText;

                    await SaveTranscriptAsync(finalText, saveFileDialog.FileName, selectedFormat);

                    // 3. УСПЕШНОЕ ЗАВЕРШЕНИЕ
                    UpdateCircularProgress(TranProgressBar, TranProgressText, 100);
                    if (TranProgressBar.Template.FindName("ProgressPath", TranProgressBar) is System.Windows.Shapes.Path pPath)
                        pPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#06BA63"));
                }
                else
                {
                    string errLog = string.Join("\n", res.ErrorOutput ?? Array.Empty<string>());
                    MessageBox.Show($"Файл субтитров не создан.\nЛог: {errLog}", "Ошибка");
                    TranProgressText.Text = "Ошибка";
                }
            }
            catch (OperationCanceledException)
            {
                // 4. ОБРАБОТКА ОТМЕНЫ
                UpdateCircularProgress(TranProgressBar, TranProgressText, 0);
                if (TranProgressBar.Template.FindName("ProgressPath", TranProgressBar) is System.Windows.Shapes.Path pPath)
                    pPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#34E5FF"));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Исключение: {ex.Message}");
                TranProgressText.Text = "Сбой";
                if (TranProgressBar.Template.FindName("ProgressPath", TranProgressBar) is System.Windows.Shapes.Path pPath)
                    pPath.Stroke = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DB504A"));
            }
            finally
            {
                // 5. ВОЗВРАЩАЕМ ВСЁ В ИСХОДНОЕ СОСТОЯНИЕ
                _isDownloading = false;
                _cts?.Dispose();
                _cts = null;
                try { Directory.Delete(tempDir, true); } catch { }

                if (btn.Content is System.Windows.Shapes.Path pathIconReset)
                    pathIconReset.Data = originalData;
            }
        }

        private string ConvertSubtitleToTxt(string content)
        {
            var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            var result = new System.Text.StringBuilder();

            foreach (var line in lines)
            {
                string trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed) ||
                    trimmed.All(char.IsDigit) ||
                    trimmed.Contains("-->") ||
                    trimmed.StartsWith("WEBVTT"))
                {
                    continue;
                }
                result.AppendLine(trimmed);
            }
            return result.ToString();
        }

        private async Task SaveTranscriptAsync(string text, string path, string format)
        {
            if (format == "TXT" || format == "MD")
            {
                await File.WriteAllTextAsync(path, text);
            }
            else if (format == "DOCX")
            {
                using (var document = DocX.Create(path))
                {
                    document.InsertParagraph(text);
                    document.Save();
                }
            }
            else if (format == "PDF")
            {
                QuestPDF.Settings.UseSystemFonts = true;

                QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Margin(50);
                        page.Content().Text(text)
                            .FontFamily("Segoe UI")
                            .FontSize(12);
                    });
                }).GeneratePdf(path);
            }
        }

        private async Task ExecuteWithProgressAsync(
    Button btn,
    ProgressBar pBar,
    TextBlock pText,
    Func<IProgress<double>, CancellationToken, Task> downloadLogic,
    string? tempDir = null)
        {
            object originalContent = btn.Content;
            Geometry? originalData = (btn.Content as System.Windows.Shapes.Path)?.Data;

            try
            {
                _isDownloading = true;
                _cts = new CancellationTokenSource();

                if (btn.Content is System.Windows.Shapes.Path pathIcon)
                    pathIcon.Data = Geometry.Parse("M16.4131 0.00488281C25.0587 0.223981 32 7.30155 32 16L31.9951 16.4131C31.776 25.0587 24.6984 32 16 32L15.5869 31.9951C7.07854 31.7795 0.220502 24.9215 0.00488281 16.4131L0 16C0 7.16344 7.16344 0 16 0L16.4131 0.00488281ZM16 3C8.8203 3 3 8.8203 3 16C3 23.1797 8.8203 29 16 29C23.1797 29 29 23.1797 29 16C29 8.8203 23.1797 3 16 3ZM23 13C24.6569 13 26 14.3431 26 16C26 17.6569 24.6569 19 23 19H9C7.34315 19 6 17.6569 6 16C6 14.3431 7.34315 13 9 13H23Z");

                UpdateCircularProgress(pBar, pText, 0);
                if (pBar.Template.FindName("ProgressPath", pBar) is System.Windows.Shapes.Path pPath)
                    pPath.Stroke = Brushes.DeepSkyBlue;

                double maxPercent = 0;
                var progress = new Progress<double>(p =>
                {
                    if (_cts == null || _cts.IsCancellationRequested) return;

                    if (p > maxPercent) maxPercent = p;
                    if (maxPercent > 99) maxPercent = 99;

                    UpdateCircularProgress(pBar, pText, maxPercent);

                    if (p == 0 && maxPercent > 90) pText.Text = "Слияние...";
                });

                await downloadLogic(progress, _cts.Token);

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
                _isDownloading = false;
                _cts?.Dispose();
                _cts = null;

                if (btn.Content is System.Windows.Shapes.Path pathIconReset)
                    pathIconReset.Data = originalData;
               
                if (tempDir != null)
                {
                    try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
                }
            }
        }

        private async Task DownloadMediaAsync(string formatString, string outputPath,
     ProgressBar pBar, TextBlock pText, Button btn, bool extractAudio, OptionSet? customOptions = null)
        {
            // Создаем временную папку
            string tempDir = Path.Combine(Path.GetTempPath(), "YourCrab_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            // Вызываем нашу обертку
            await ExecuteWithProgressAsync(btn, pBar, pText, async (progress, token) =>
            {
                OptionSet opts = customOptions ?? new OptionSet
                {
                    Format = formatString,
                    JsRuntimes = "deno",
                    ExtractAudio = extractAudio,
                    AudioFormat = extractAudio ? AudioConversionFormat.Mp3 : AudioConversionFormat.Best,
                    MergeOutputFormat = DownloadMergeFormat.Mp4
                };
                opts.Output = Path.Combine(tempDir, "tempfile.%(ext)s");

                // Связываем прогресс yt-dlp с нашим репортером
                var ytdlProgress = new Progress<DownloadProgress>(p =>
                {
                    if (p.Progress >= 0) progress.Report(p.Progress * 100);
                });

                var res = await _ytdl.RunVideoDownload(_currentVideoData!.WebpageUrl,
                    overrideOptions: opts, progress: ytdlProgress, ct: token);

                if (!res.Success)
                    throw new Exception(string.Join("\n", res.ErrorOutput ?? Array.Empty<string>()));

                // Переносим файл из Temp туда, куда просил пользователь
                string targetExt = Path.GetExtension(outputPath);
                string downloadedFile = Path.Combine(tempDir, "tempfile" + targetExt);

                if (File.Exists(downloadedFile))
                {
                    File.Move(downloadedFile, outputPath, true);
                }
                else
                {
                    var files = Directory.GetFiles(tempDir, "*" + targetExt);
                    if (files.Length > 0) File.Move(files[0], outputPath, true);
                    else throw new Exception("Скачанный файл не найден во временной папке.");
                }
            }, tempDir); // Передаем tempDir для авто-очистки
        }

        private async Task DownloadImageAsync(string imageUrl, string outputPath, string format,
     ProgressBar pBar, TextBlock pText, Button btn)
        {
            await ExecuteWithProgressAsync(btn, pBar, pText, async (progress, token) =>
            {
                using var client = new HttpClient();
                byte[] imageBytes = await client.GetByteArrayAsync(imageUrl, token);

                if (format == "PNG")
                {
                    using var ms = new MemoryStream(imageBytes);
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = ms;
                    bmp.EndInit();

                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bmp));
                    using var fs = File.Create(outputPath);
                    encoder.Save(fs);
                }
                else
                {
                    await File.WriteAllBytesAsync(outputPath, imageBytes, token);
                }
            }); // tempDir не передаем
        }

        private async Task DownloadSubsOrTranscriptAsync(string langCode, string selectedFormat,
    string outputPath, ProgressBar pBar, TextBlock pText, Button btn, bool isTranscript, AudioTrackOption selectedLang)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "YourCrab_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            await ExecuteWithProgressAsync(btn, pBar, pText, async (progress, token) =>
            {
                var opts = new OptionSet
                {
                    SkipDownload = true,
                    WriteSubs = true,
                    WriteAutoSubs = true,
                    Output = Path.Combine(tempDir, "%(id)s.%(ext)s")
                };
                if (!isTranscript) opts.ConvertSubs = selectedFormat.ToLower();
                opts.AddCustomOption("--sub-langs", langCode);

                var res = await _ytdl.RunVideoDownload(_currentVideoData!.WebpageUrl, overrideOptions: opts, ct: token);

                var ext = isTranscript ? "" : selectedFormat.ToLower();
                var files = Directory.GetFiles(tempDir).Where(f => isTranscript ? (f.EndsWith(".srt") || f.EndsWith(".vtt")) : f.EndsWith("." + ext));
                var subtitleFile = files.FirstOrDefault();

                if (subtitleFile == null)
                    throw new Exception("Файл субтитров не создан. Возможно, для этого видео нет выбранного языка.");

                string content = await File.ReadAllTextAsync(subtitleFile, token);

                if (isTranscript)
                {
                    string cleanText = ConvertSubtitleToTxt(content);
                    string finalText = $"Язык транскрипции: {selectedLang.DisplayName} ({langCode})\n\n" + cleanText;
                    await SaveTranscriptAsync(finalText, outputPath, selectedFormat);
                }
                else
                {
                    string header = $"[Language: {selectedLang.DisplayName} ({langCode})]\n\n";
                    await File.WriteAllTextAsync(outputPath, header + content, System.Text.Encoding.UTF8);
                }
            }, tempDir);
        }

        // Вспомогательный метод для безопасного имени файла
        private string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "video";
            var invalid = Path.GetInvalidFileNameChars();
            return string.Concat(name.Where(c => !invalid.Contains(c))).Trim();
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
        }

        private void LogoButton_MouseUp(object sender, MouseEventArgs e)
        {
            var durationUp = TimeSpan.FromMilliseconds(200);
            var easeBack = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 };

            LogoSquash.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, durationUp) { EasingFunction = easeBack });
            LogoSquash.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, durationUp) { EasingFunction = easeBack });
            LogoTilt.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, durationUp) { EasingFunction = easeBack });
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
    }
}