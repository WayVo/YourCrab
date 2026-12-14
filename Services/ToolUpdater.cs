using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace YoutubeVideoGrabber.Services;

public class ToolUpdater
{
    private static readonly TimeSpan HeavyToolInterval = TimeSpan.FromDays(7);

    private readonly string _toolsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools");
    private readonly string _stateFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YoutubeVideoGrabber", "tools-state.json");

    public bool IsUpdating { get; private set; }

    public async Task UpdateAllAsync(CancellationToken token = default)
    {
        IsUpdating = true;
        try
        {
            await UpdateYtDlpAsync(token);
            await UpdateIfDueAsync("ffmpeg", () => YoutubeDLSharp.Utils.DownloadFFmpeg(), token);
            await UpdateIfDueAsync("deno", () => YoutubeDLSharp.Utils.DownloadDeno(), token);
        }
        catch (Exception ex) { Debug.WriteLine($"[ToolUpdater] {ex}"); }
        finally { IsUpdating = false; }
    }

    private async Task UpdateYtDlpAsync(CancellationToken token)
    {
        var exe = Path.Combine(_toolsDir, "yt-dlp.exe");
        if (!File.Exists(exe)) return;

        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = "-U",
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            if (proc != null) await proc.WaitForExitAsync(token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"[ToolUpdater] yt-dlp: {ex.Message}");
        }
    }

    private async Task UpdateIfDueAsync(string name, Func<Task> download, CancellationToken token)
    {
        if (!IsDue(name)) return;

        var cwd = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(_toolsDir);
            await download();
            MarkUpdated(name);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Debug.WriteLine($"[ToolUpdater] {name}: {ex.Message}");
        }
        finally
        {
            Directory.SetCurrentDirectory(cwd);
        }
    }


    private bool IsDue(string tool)
    {
        try
        {
            if (!File.Exists(_stateFile)) return true;
            var state = JsonSerializer.Deserialize<Dictionary<string, DateTime>>(
                File.ReadAllText(_stateFile));
            return state == null || !state.TryGetValue(tool, out var last)
                || DateTime.UtcNow - last >= HeavyToolInterval;
        }
        catch { return true; }
    }

    private void MarkUpdated(string tool)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_stateFile)!);
            var state = File.Exists(_stateFile)
                ? JsonSerializer.Deserialize<Dictionary<string, DateTime>>(File.ReadAllText(_stateFile)) ?? new()
                : new();
            state[tool] = DateTime.UtcNow;
            File.WriteAllText(_stateFile, JsonSerializer.Serialize(state));
        }
        catch { }
    }
}