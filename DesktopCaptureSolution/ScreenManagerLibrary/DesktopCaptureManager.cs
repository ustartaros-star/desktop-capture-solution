using System.Drawing;
using System.Text;

using DXGIScreenCaptureLibrary;

using GdiCaptureLibrary;

using ModelLibrary;

using ScreenManagerLibrary.Models;

using WGCCaptureLibrary;

using static ModelLibrary.Win32API;

namespace ScreenManagerLibrary;

/// <summary>
/// 采集管理器，负责管理屏幕捕获的生命周期和资源
/// </summary>
public class DesktopCaptureManager
{
    private IDesktopCapture desktopCapture;
    /// <summary>
    /// 新帧到达事件
    /// </summary>
    public event EventHandler<CaptureFrame> FrameArrived;

    public Size CaptureSize
    {
        get
        {
            if (this.desktopCapture == null) return default;
            return this.desktopCapture.CurrentSize;
        }
    }
    private void InitMode(CaptureMode mode)
    {
        switch (mode)
        {
            case CaptureMode.Auto:
                this.desktopCapture = DetectOptimalMode();
                break;
            case CaptureMode.DXGI:
                this.desktopCapture = new MonitorDxgiCapture();
                break;
            case CaptureMode.WGC:
                this.desktopCapture = new WgcCapture(CaptureType.Screen);
                break;
            case CaptureMode.GDI:
                this.desktopCapture = new GDICapture();
                break;
        }

        this.desktopCapture.FrameArrived += this.DesktopCapture_FrameArrived;
    }

    private static IDesktopCapture DetectOptimalMode()
    {
        try
        {
            IntPtr hWnd = Win32API.GetForegroundWindow();
            if (hWnd != IntPtr.Zero)
            {
                string className = GetClassName(hWnd);
                if (className != "Progman" && className != "Shell_TrayWnd")
                {
                    // 使用DXGI
                    return new MonitorDxgiCapture();
                }
                else
                {
                    return new WgcCapture(CaptureType.Screen);
                }
            }
        }
        catch
        {

        }
        return new GDICapture();
    }

    private static string GetClassName(IntPtr hWnd)
    {
        var sb = new StringBuilder(256);
        _ = Win32API.GetClassName(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private void DesktopCapture_FrameArrived(object sender, CaptureFrame e)
    {
        this.FrameArrived?.Invoke(this, e);
    }

    public void StartCapture(CaptureMode mode)
    {
        this.desktopCapture?.StopCapture();
        this.InitMode(mode);
        this.desktopCapture.StartCapture();
    }

    public void StopCapture()
    {
        if (this.desktopCapture != null)
        {
            this.desktopCapture.StopCapture();

            this.desktopCapture.FrameArrived -= this.DesktopCapture_FrameArrived;
        }
       
    }
}
