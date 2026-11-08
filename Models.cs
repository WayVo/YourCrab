using System.Collections.Generic;

public class FormatOption
{
    public string FormatId { get; set; } // Расширение (mp4, webm, m4a)
    public string DisplayName { get; set; }
    public override string ToString() => DisplayName;
}

public class QualityOption
{
    public string FormatId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int Height { get; set; }
    public string Extension { get; set; } = string.Empty;
    public int? Bitrate { get; set; }
    public override string ToString() => DisplayName; // Показываем DisplayName в ComboBox
}

public class AudioTrackOption
{
    public string LanguageCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsNoAudio { get; set; }
    public bool IsOriginal { get; set; }
    public override string ToString() => DisplayName;
}

public class ThumbnailOption
{
    public string Url { get; set; } = string.Empty;
    public int Width { get; set; }
    public int Height { get; set; }
    public string DisplayName => $"{Width}x{Height}";
    public override string ToString() => DisplayName;
}