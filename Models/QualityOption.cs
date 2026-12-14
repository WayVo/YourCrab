namespace YoutubeVideoGrabber.Models;

public class QualityOption
{
    public string FormatId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int Height { get; set; }
    public string Extension { get; set; } = string.Empty;
    public int? Bitrate { get; set; }
    public override string ToString() => DisplayName;
}
