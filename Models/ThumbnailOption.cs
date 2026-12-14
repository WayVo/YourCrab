namespace YoutubeVideoGrabber.Models;

public class ThumbnailOption
{
    public string Url { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
    public string DisplayName => $"{Width}x{Height}";
    public override string ToString() => DisplayName;
}
