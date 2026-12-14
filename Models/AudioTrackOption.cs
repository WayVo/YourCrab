using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace YoutubeVideoGrabber.Models;

public class AudioTrackOption
{
    public string LanguageCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsNoAudio { get; set; }
    public bool IsOriginal { get; set; }
    public override string ToString() => DisplayName;
}
