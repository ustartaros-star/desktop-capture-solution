using System.Drawing;
using System.Runtime.InteropServices;

using ModelLibrary;

namespace GdiCaptureLibrary;

/// <summary>
/// GDI捕获类（屏幕、窗口截图）
/// </summary>
public class GDICapture : IDesktopCapture
{
    private CancellationTokenSource captureTokenSource;
    private Task task;
    private bool disposedValue;

    public Size CurrentSize { get; set; }

    /// <summary>
    /// 新帧到达事件
    /// </summary>
    public event EventHandler<CaptureFrame> FrameArrived;
    /// <summary>
    /// 截图屏幕
    /// </summary>
    /// <returns></returns>
    public static Bitmap CaptureScreen1()
    {
        IntPtr desktopWindow = Win32API.GetDesktopWindow();
        //获取窗口位置大小
        Win32API.GetWindowRect(desktopWindow, out var lpRect);
        return CaptureScreenByGraphics(0, 0, lpRect.Width, lpRect.Height);
    }

    /// <summary>
    /// 截图屏幕
    /// </summary>
    /// <param name="x">x坐标</param>
    /// <param name="y">y坐标</param>
    /// <param name="width">截取的宽度</param>
    /// <param name="height">截取的高度</param>
    /// <returns></returns>
    public static Bitmap CaptureScreenByGraphics(int x, int y, int width, int height)
    {
        var bitmap = new Bitmap(width, height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(x, y, 0, 0, new System.Drawing.Size(width, height), CopyPixelOperation.SourceCopy);
        return bitmap;
    }

    public void StartCapture()
    {
        if (this.captureTokenSource != null) return; //已经在采集了
        this.captureTokenSource = new CancellationTokenSource();

        this.task = Task.Run(() =>
        {
            while (!this.captureTokenSource.IsCancellationRequested)
            {
                //循环采图
                var captureFrame = this.CaptureFrame();
                if (captureFrame != null)
                {
                    //触发事件
                    this.FrameArrived?.Invoke(this, captureFrame);
                }
            }
        });
    }

    private CaptureFrame CaptureFrame()
    {
        try
        {
            IntPtr desktopWindow = Win32API.GetDesktopWindow();
            Win32API.GetWindowRect(desktopWindow, out var lpRect);
            int width = lpRect.Width;
            int height = lpRect.Height;

            IntPtr windowDc = Win32API.GetWindowDC(desktopWindow);
            IntPtr compatibleDc = Win32API.CreateCompatibleDC(windowDc);
            IntPtr compatibleBitmap = Win32API.CreateCompatibleBitmap(windowDc, width, height);
            IntPtr oldBitmap = Win32API.SelectObject(compatibleDc, compatibleBitmap);

            // 复制屏幕内容到兼容位图
            Win32API.BitBlt(compatibleDc, 0, 0, width, height, windowDc, lpRect.Left, lpRect.Top, CopyPixelOperation.SourceCopy);

            // 准备 BITMAPINFO，请求 32bpp 自上而下的像素数据
            Win32API.BITMAPINFO bmi = new Win32API.BITMAPINFO();
            bmi.bmiHeader.biSize = (uint)Marshal.SizeOf<Win32API.BITMAPINFOHEADER>();
            bmi.bmiHeader.biWidth = width;
            bmi.bmiHeader.biHeight = -height; // 负值使行序从上到下
            bmi.bmiHeader.biPlanes = 1;
            bmi.bmiHeader.biBitCount = 32;
            bmi.bmiHeader.biCompression = 0; // BI_RGB
            bmi.bmiHeader.biSizeImage = 0;
            bmi.bmiColors = new Win32API.RGBQUAD[1]; // 必须分配一个元素，即使不使用

            int totalBytes = width * height * 4;
            IntPtr dataFrame = Marshal.AllocHGlobal(totalBytes);

            this.CurrentSize = new Size(width, height);
            // 从兼容位图获取 DIB 数据（直接填充 dataFrame）
            int scanLines = Win32API.GetDIBits(windowDc, compatibleBitmap, 0, (uint)height, dataFrame, ref bmi, 0);
            if (scanLines == 0)
            {
                Marshal.FreeHGlobal(dataFrame);
                dataFrame = IntPtr.Zero;
            }
            // 注意：此处不要再调用 CopyMemory！GetDIBits 已填充 dataFrame。

            // 清理 GDI 对象（必须在 GetDIBits 之后，因为可能用到 DC）
            Win32API.SelectObject(compatibleDc, oldBitmap);
            Win32API.DeleteObject(compatibleBitmap);
            Win32API.DeleteDC(compatibleDc);
            Win32API.ReleaseDC(desktopWindow, windowDc);

            if (dataFrame == IntPtr.Zero)
                return null;

            return new CaptureFrame() { FrameData = dataFrame, Size = new Size(width, height) };
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void StopCapture()
    {
        if (this.captureTokenSource == null) return; //没有在采集
        this.captureTokenSource.Cancel();
        while (true)
        {
            if (this.task.IsCompleted)
                break;
            Thread.Sleep(100);
        }

        this.captureTokenSource = null;
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            if (disposing)
            {
                // TODO: 释放托管状态(托管对象)
                this.StopCapture();
            }

            // TODO: 释放未托管的资源(未托管的对象)并重写终结器
            // TODO: 将大型字段设置为 null
            disposedValue = true;
        }
    }

    // // TODO: 仅当“Dispose(bool disposing)”拥有用于释放未托管资源的代码时才替代终结器
    // ~GDICapture()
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
