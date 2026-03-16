namespace ModelLibrary;

/// <summary>
/// 采集接口，定义了屏幕捕获的基本功能和事件
/// </summary>
public interface IDesktopCapture : IDisposable
{
    /// <summary>
    /// 新帧到达事件
    /// </summary>
    public event EventHandler<CaptureFrame> FrameArrived;

    /// <summary>
    /// 开始采集
    /// </summary>
    void StartCapture();

    /// <summary>
    /// 结束采集
    /// </summary>
    void StopCapture();

    /// <summary>
    /// 当前图像尺寸
    /// </summary>
     System.Drawing.Size CurrentSize { get; set; }
}
