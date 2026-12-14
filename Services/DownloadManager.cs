using YoutubeDLSharp.Metadata;
using YoutubeDLSharp.Options;

namespace YoutubeVideoGrabber.Services;

public class DownloadManager : IDisposable
{
    private readonly DownloadService _downloadService;
    private readonly Dictionary<object, CancellationTokenSource> _activeDownloads = new();

    public DownloadManager(DownloadService downloadService)
    {
        _downloadService = downloadService;
    }

    public Task<VideoData> GetVideoDataAsync(string url, CancellationToken token = default)
        => _downloadService.GetVideoDataAsync(url, token);

    public Task DownloadMediaAsync(string url, string formatString, string outputPath,
        bool extractAudio, OptionSet? customOptions, IProgress<double> progress, CancellationToken token)
        => _downloadService.DownloadMediaAsync(url, formatString, outputPath,
            extractAudio, customOptions, progress, token);

    public Task DownloadImageAsync(string imageUrl, string outputPath, string format,
        IProgress<double> progress, CancellationToken token)
        => _downloadService.DownloadImageAsync(imageUrl, outputPath, format, progress, token);

    public Task DownloadSubsOrTranscriptAsync(string url, string langCode, string selectedFormat,
        string outputPath, bool isTranscript, string langDisplayName,
        IProgress<double> progress, CancellationToken token)
        => _downloadService.DownloadSubsOrTranscriptAsync(url, langCode, selectedFormat,
            outputPath, isTranscript, langDisplayName, progress, token);

    public bool IsActive(object key) => _activeDownloads.ContainsKey(key);

    public bool TryCancel(object key)
    {
        if (_activeDownloads.TryGetValue(key, out var cts))
        {
            cts.Cancel();
            return true;
        }
        return false;
    }

    public void CancelAll()
    {
        foreach (var cts in _activeDownloads.Values.ToList())
            cts.Cancel();
        _activeDownloads.Clear();
    }
    public async Task ExecuteAsync(object key, Func<CancellationToken, Task> downloadLogic)
    {
        var cts = new CancellationTokenSource();
        _activeDownloads[key] = cts;

        try
        {
            await downloadLogic(cts.Token);
        }
        finally
        {
            _activeDownloads.Remove(key);
            cts.Dispose();
        }
    }

    public void Dispose() => CancelAll();
}