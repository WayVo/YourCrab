namespace YoutubeVideoGrabber.Models;

public class FormatOption
{
    public string FormatId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public override string ToString() => DisplayName;
}
