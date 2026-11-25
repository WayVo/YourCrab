using System;
using System.Collections.Generic;
using System.Linq;
using YoutubeDLSharp.Metadata;

namespace YoutubeVideoGrabber.Helpers
{
    public static class FormatParser
    {
        // ==========================================
        // ВИДЕО
        // ==========================================
        public static List<string> GetVideoExtensions(VideoData data)
        {
            var uniqueExtensions = data.Formats
                .Where(f => f.VideoCodec != "none")
                .Select(f => f.Extension)
                .Distinct()
                .ToList();

            return uniqueExtensions.OrderByDescending(ext => ext == "mp4").ToList();
        }

        public static List<QualityOption> GetVideoQualities(VideoData data, string selectedExt)
        {
            return data.Formats
                .Where(f => f.VideoCodec != "none" && f.Extension == selectedExt && f.Height.HasValue)
                .GroupBy(f => f.Height!.Value)
                .Select(g => g.First())
                .OrderByDescending(f => f.Height!.Value)
                .Select(f => new QualityOption
                {
                    FormatId = f.FormatId,
                    Height = f.Height!.Value,
                    Extension = f.Extension,
                    DisplayName = $"{f.Height}p"
                })
                .ToList();
        }

        // ==========================================
        // АУДИО
        // ==========================================
        public static List<string> GetAudioFormats(VideoData data)
        {
            var audioFormats = new List<string> { "MP3" };
            var nativeFormats = data.Formats
                .Where(f => f.AudioCodec != "none" && (f.VideoCodec == "none" || string.IsNullOrEmpty(f.VideoCodec)))
                .Select(f =>
                {
                    string ext = f.Extension.ToUpper();
                    if (ext == "MP4") ext = "M4A";
                    return ext;
                })
                .Distinct()
                .ToList();

            audioFormats.AddRange(nativeFormats);
            return audioFormats;
        }

        public static List<QualityOption> GetAudioQualities(VideoData data, string selectedFormat)
        {
            string sourceExtFilter = selectedFormat == "MP3" ? "m4a" : selectedFormat.ToLower();

            var availableAudio = data.Formats
                .Where(f => f.AudioCodec != "none" && (f.VideoCodec == "none" || string.IsNullOrEmpty(f.VideoCodec)))
                .ToList();

            if (!availableAudio.Any())
                availableAudio = data.Formats.Where(f => f.AudioCodec != "none").ToList();

            if (sourceExtFilter == "m4a" && !availableAudio.Any(x => x.Extension == "m4a"))
                sourceExtFilter = availableAudio.FirstOrDefault()?.Extension ?? "m4a";

            return availableAudio
                .Where(f => f.Extension == sourceExtFilter)
                .GroupBy(f => Math.Round(f.AudioBitrate ?? 0))
                .Select(g => g.First())
                .OrderByDescending(f => f.AudioBitrate ?? 0)
                .Select(f => new QualityOption
                {
                    FormatId = f.FormatId,
                    Bitrate = (int)Math.Round(f.AudioBitrate ?? 0),
                    DisplayName = f.AudioBitrate.HasValue
                        ? $"{(int)Math.Round(f.AudioBitrate.Value)}kbps"
                        : (f.AudioCodec?.ToUpper() ?? "Audio")
                })
                .ToList();
        }

        public static List<AudioTrackOption> GetAudioTracks(VideoData data, bool includeNoAudio = false, string? selectedExt = null)
        {
            var availableAudio = data.Formats
                .Where(f => f.AudioCodec != "none" && (f.VideoCodec == "none" || string.IsNullOrEmpty(f.VideoCodec)))
                .ToList();

            if (!availableAudio.Any())
                availableAudio = data.Formats.Where(f => f.AudioCodec != "none").ToList();

            if (selectedExt != null)
            {
                string sourceExtFilter = selectedExt == "MP3" ? "m4a" : selectedExt.ToLower();
                if (sourceExtFilter == "m4a" && !availableAudio.Any(x => x.Extension == "m4a"))
                    sourceExtFilter = availableAudio.FirstOrDefault()?.Extension ?? "m4a";

                var filtered = availableAudio.Where(f => f.Extension == sourceExtFilter).ToList();
                if (filtered.Any()) availableAudio = filtered;
            }

            var uniqueLangs = availableAudio
                .GroupBy(f => f.Language ?? "orig")
                .Select(g => new
                {
                    Lang = g.Key,
                    IsOriginal = g.Any(x => x.FormatNote?.ToLower().Contains("original") == true) || g.Key == "orig"
                })
                .ToList();

            var audioOptions = new List<AudioTrackOption>();

            if (includeNoAudio)
                audioOptions.Add(new AudioTrackOption { IsNoAudio = true, DisplayName = "Без звука" });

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
            return audioOptions;
        }

        // ==========================================
        // ОБЛОЖКА
        // ==========================================
        public static List<ThumbnailOption> GetThumbnailOptions(VideoData data)
        {
            if (data.Thumbnails == null) return new List<ThumbnailOption>();

            return data.Thumbnails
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
        }

        // ==========================================
        // СУБТИТРЫ И ТРАНСКРИПЦИЯ
        // ==========================================
        public static List<AudioTrackOption> GetSubtitleLanguages(VideoData data)
        {
            var subtitleLangs = new List<AudioTrackOption>();

            if (data.Subtitles != null)
            {
                foreach (var sub in data.Subtitles)
                    subtitleLangs.Add(new AudioTrackOption { LanguageCode = sub.Key, DisplayName = sub.Key.ToUpper() });
            }

            string mainLang = data.Formats
                .Where(f => f.AudioCodec != "none" && !string.IsNullOrEmpty(f.Language))
                .Select(f => f.Language)
                .FirstOrDefault() ?? "en";

            if (data.AutomaticCaptions != null && data.AutomaticCaptions.ContainsKey(mainLang))
            {
                if (!subtitleLangs.Any(x => x.LanguageCode == mainLang))
                    subtitleLangs.Add(new AudioTrackOption { LanguageCode = mainLang, DisplayName = $"{mainLang.ToUpper()} (Авто)" });
            }

            return subtitleLangs;
        }
    }
}