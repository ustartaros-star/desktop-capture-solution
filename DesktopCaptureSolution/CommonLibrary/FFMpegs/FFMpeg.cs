using FFmpeg.AutoGen;

namespace CommonLibrary.FFMpegs;

public static class StaticPropertys
{
    public static string RootPath
    {
        get => ffmpeg.RootPath;
        set => ffmpeg.RootPath = value;
    }
    public static bool IsFFMpeg { get;  set; }
}
