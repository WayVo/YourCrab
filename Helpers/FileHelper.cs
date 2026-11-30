using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace YoutubeVideoGrabber.Helpers
{
    public static class FileHelper
    {
        public static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "video";

            var invalid = Path.GetInvalidFileNameChars();
            string cleanName = string.Concat(name.Where(c => !invalid.Contains(c))).Trim();

            return string.IsNullOrEmpty(cleanName) ? "video" : cleanName;
        }

        public static string CreateTempDirectory()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "YourCrab_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            return tempDir;
        }

        public static void DeleteDirectorySafe(string path)
        {
            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }
            catch
            {

            }
        }
        public static void ShowFileInExplorer(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    Process.Start("explorer.exe", $"/select,\"{filePath}\"");
                }
                else
                {
                    string? dir = Path.GetDirectoryName(filePath);
                    if (Directory.Exists(dir))
                        Process.Start("explorer.exe", $"\"{dir}\"");
                }
            }
            catch { }
        }
    }
}