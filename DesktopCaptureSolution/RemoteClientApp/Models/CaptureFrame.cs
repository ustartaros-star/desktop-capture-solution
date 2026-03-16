using System.Drawing;

namespace RemoteClientApp.Models;

public class CaptureFrame
{
    public Size  Size { get; set; }

    public byte[] FrameBuf { get; set; }
}
