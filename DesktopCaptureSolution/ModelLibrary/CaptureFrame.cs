using System.Drawing;
using System.Runtime.InteropServices;

namespace ModelLibrary;

/// <summary>
/// 捕获帧信息
/// </summary>
public class CaptureFrame : IDisposable
{
    private bool disposedValue;

    /// <summary>
    /// 当前帧数据尺寸
    /// </summary>
    public Size Size { get; set; }

    /// <summary>
    /// 当前帧数据指针
    /// </summary>
    public IntPtr FrameData { get; set; }

    /// <summary>
    ///  4 bytes per pixel in BGRA format
    /// </summary>
    public int FrameStep { get; set; } = 4;

    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            if (disposing)
            {
                // TODO: 释放托管状态(托管对象)
                if (this.FrameData != IntPtr.Zero)
                    Marshal.FreeHGlobal(this.FrameData);
            }

            // TODO: 释放未托管的资源(未托管的对象)并重写终结器
            // TODO: 将大型字段设置为 null
            disposedValue = true;
        }
    }

    // // TODO: 仅当“Dispose(bool disposing)”拥有用于释放未托管资源的代码时才替代终结器
    // ~CaptureFrame()
    // {
    //     // 不要更改此代码。请将清理代码放入“Dispose(bool disposing)”方法中
    //     Dispose(disposing: false);
    // }

    public void Dispose()
    {
        // 不要更改此代码。请将清理代码放入“Dispose(bool disposing)”方法中
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
