using QuestPDF.Fluent;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Xceed.Words.NET;
using YoutubeDLSharp;
using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;
using YoutubeVideoGrabber.Helpers;

namespace YoutubeVideoGrabber.Services
{
    public class DownloadService
    {
        private readonly YoutubeDL _ytdl;

        public DownloadService()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _ytdl = new YoutubeDL
            {
                YoutubeDLPath = Path.Combine(baseDir, "tools", "yt-dlp.exe"),
                FFmpegPath = Path.Combine(baseDir, "tools", "ffmpeg.exe"),
                OutputFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
            };
        }

        // VIDEO & AUDIO DOWNLOAD
        public async Task<VideoData> GetVideoDataAsync(string url, CancellationToken token = default)
        {
            var res = await _ytdl.RunVideoDataFetch(url, ct: token);

            if (!res.Success)
            {
                string errorMsg = string.Join("\n", res.ErrorOutput ?? Array.Empty<string>());
                throw new Exception(errorMsg);
            }

            return res.Data;
        }

        public async Task DownloadMediaAsync(string url, string formatString, string outputPath,
            bool extractAudio, OptionSet? customOptions, IProgress<double> progress, CancellationToken token)
        {
            string tempDir = FileHelper.CreateTempDirectory();

            try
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

                var ytdlProgress = new Progress<DownloadProgress>(p =>
                {
                    if (p.Progress >= 0) progress.Report(p.Progress * 100);
                });

                var res = await _ytdl.RunVideoDownload(url, overrideOptions: opts, progress: ytdlProgress, ct: token);

                if (!res.Success)
                    throw new Exception(string.Join("\n", res.ErrorOutput ?? Array.Empty<string>()));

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
            }
            finally
            {
                FileHelper.DeleteDirectorySafe(tempDir);
            }
        }

        // IMAGE DOWNLOAD
        public async Task DownloadImageAsync(string imageUrl, string outputPath, string format, IProgress<double> progress, CancellationToken token)
        {
            using var client = new HttpClient();
            progress.Report(50);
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
            progress.Report(100);
        }

        // SUBTITLES & TRANSCRIPTION DOWNLOAD
        public async Task DownloadSubsOrTranscriptAsync(string url, string langCode, string selectedFormat,
           string outputPath, bool isTranscript, string langDisplayName, IProgress<double> progress, CancellationToken token)
        {
            string tempDir = FileHelper.CreateTempDirectory();
            progress.Report(0);

            try
            {
                var opts = new OptionSet
                {
                    SkipDownload = true,
                    WriteSubs = true,
                    WriteAutoSubs = true,
                    Output = Path.Combine(tempDir, "%(id)s.%(ext)s")
                };

                if (!isTranscript)
                    opts.ConvertSubs = selectedFormat.ToLower();

                opts.AddCustomOption("--sub-langs", langCode);

                var res = await _ytdl.RunVideoDownload(url, overrideOptions: opts, ct: token);
                progress.Report(50);

                var ext = isTranscript ? "" : selectedFormat.ToLower();
                var files = Directory.GetFiles(tempDir).Where(f =>
                    isTranscript ? (f.EndsWith(".srt") || f.EndsWith(".vtt")) : f.EndsWith("." + ext));

                var subtitleFile = files.FirstOrDefault();

                if (subtitleFile == null)
                    throw new Exception("Файл субтитров не создан. Возможно, для этого видео нет выбранного языка.");

                string content = await File.ReadAllTextAsync(subtitleFile, token);
                string header = isTranscript
                    ? $"Язык транскрипции: {langDisplayName} ({langCode})\n\n"
                    : $"[Language: {langDisplayName} ({langCode})]\n\n";

                if (isTranscript)
                {
                    string cleanText = ConvertSubtitleToTxt(content);
                    await SaveTranscriptAsync(header + cleanText, outputPath, selectedFormat);
                }
                else
                {
                    await File.WriteAllTextAsync(outputPath, header + content, System.Text.Encoding.UTF8, token);
                }

                progress.Report(100);
            }
            finally
            {
                FileHelper.DeleteDirectorySafe(tempDir);
            }
        }

        private string ConvertSubtitleToTxt(string srt)
        {
            var lines = srt.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            var result = new System.Text.StringBuilder();

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) ||
                    line.Trim().All(char.IsDigit) ||
                    line.Contains("-->") ||
                    line.StartsWith("WEBVTT"))
                {
                    continue;
                }
                result.AppendLine(line.Trim());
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
    }
}