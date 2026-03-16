namespace ScreenManagerLibrary.Models;

/// <summary>
/// 采集模式
/// </summary>
public enum CaptureMode
{
    /// <summary>
    /// 自动选择采集模式，系统会根据当前环境和条件自动选择最适合的屏幕捕获方法。这种模式通常会优先选择性能更高、资源消耗更低的捕获方式，以提供更流畅的屏幕捕获体验。使用自动模式可以简化开发过程，因为开发者不需要手动指定捕获方法，系统会根据实际情况做出最佳选择。
    /// </summary>
    Auto = 0,

    /// <summary>
    /// 使用DXGI进行屏幕捕获，DXGI（DirectX Graphics Infrastructure）是一种用于高性能图形和视频处理的API，适用于现代Windows系统。使用DXGI进行屏幕捕获通常可以提供更高的性能和更低的延迟，特别是在捕获全屏应用程序或游戏时。
    /// </summary>
    DXGI = 1,

    /// <summary>
    /// 使用WGC进行屏幕捕获，WGC（Windows Graphics Capture）是Windows 10引入的一种新的屏幕捕获API，提供了更高效和更灵活的屏幕捕获功能。WGC支持捕获整个屏幕、特定窗口或特定区域，并且能够更好地处理现代应用程序和游戏的图形输出。使用WGC进行屏幕捕获通常可以获得更好的性能和更低的资源消耗，特别是在捕获高帧率内容时。
    /// </summary>
    WGC = 2,

    /// <summary>
    /// 使用GDI进行屏幕捕获，GDI（Graphics Device Interface）是Windows的传统图形接口，适用于较旧的系统和应用程序。使用GDI进行屏幕捕获可能会导致较高的CPU使用率和较低的性能，特别是在捕获高分辨率或高帧率内容时。尽管如此，GDI仍然可以作为一种兼容性选项，在某些情况下可能是必要的选择。
    /// </summary>
    GDI = 3
}
