using System.IO;
using System.Text.Json;

namespace YoutubeVideoGrabber.Settings;

public class AppSettings
{
    public bool IsDarkTheme { get; set; } = true;
    public bool IsRussian { get; set; } = true;

    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YoutubeVideoGrabber", "settings.json");

    private static readonly object _lock = new();

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new AppSettings();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath))
                   ?? new AppSettings();
        }
        catch { return new AppSettings(); }
    }

    public void Save()
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
    }
}