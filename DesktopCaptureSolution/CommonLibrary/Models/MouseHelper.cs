//using System.Diagnostics;
//using System.Drawing;
//using System.Windows;

//using ModelLibrary;

//using Size = System.Drawing.Size;

//namespace CommonLibrary.Models;

//internal class MouseHelper
//{
//    [System.Runtime.InteropServices.DllImport("user32")]
//    private static extern int mouse_event(int dwFlags, int dx, int dy, int cButtons, int dwExtraInfo);

//    /// <summary>
//    /// 移动鼠标
//    /// </summary>
//    const int MOUSEEVENTF_MOVE = 0x0001; //移动鼠标
//    /// <summary>
//    /// 模拟鼠标左键按下
//    /// </summary>
//    const int MOUSEEVENTF_LEFTDOWN = 0x0002;// 模拟鼠标左键按下
//    /// <summary>
//    /// 模拟鼠标左键抬起
//    /// </summary>
//    const int MOUSEEVENTF_LEFTUP = 0x0004; //模拟鼠标左键抬起
//    /// <summary>
//    /// 模拟鼠标右键按下
//    /// </summary>
//    const int MOUSEEVENTF_RIGHTDOWN = 0x0008;// 模拟鼠标右键按下
//    /// <summary>
//    /// 模拟鼠标右键抬起
//    /// </summary>
//    const int MOUSEEVENTF_RIGHTUP = 0x0010;// 模拟鼠标右键抬起
//    /// <summary>
//    /// 模拟鼠标中键按下
//    /// </summary>
//    const int MOUSEEVENTF_MIDDLEDOWN = 0x0020;// 模拟鼠标中键按下
//    /// <summary>
//    /// 模拟鼠标中键抬起
//    /// </summary>
//    const int MOUSEEVENTF_MIDDLEUP = 0x0040;// 模拟鼠标中键抬起
//    /// <summary>
//    /// 标示是否采用绝对坐标
//    /// </summary>
//    const int MOUSEEVENTF_ABSOLUTE = 0x8000; //标示是否采用绝对坐标

//    /// <summary>
//    /// 鼠标滚轮滚动
//    /// </summary>
//    const int MOUSEEVENTF_WHEEL = 0x0800;     // 鼠标滚轮滚动
//    /// <summary>
//    /// 水平滚轮滚动（如果需要）
//    /// </summary>
//    const int MOUSEEVENTF_HWHEEL = 0x1000;    // 水平滚轮滚动（如果需要）

//    public static System.Drawing.Size DesktopSize;
//    static MouseHelper()
//    {
//        DesktopSize = LoadDesktopSize();
//    }

//    private static Size LoadDesktopSize()
//    {
//        try
//        {
//            // 确保在 UI 线程或使用 Dispatcher
//            if (System.Windows.Application.Current?.Dispatcher != null)
//            {
//                return System.Windows.Application.Current.Dispatcher.Invoke(() =>
//                {
//                    return new Size
//                    {
//                        Width = (int)SystemParameters.PrimaryScreenWidth,
//                        Height = (int)SystemParameters.PrimaryScreenHeight
//                    };
//                });
//            }

//            // 后备方案
//            return new Size
//            {
//                Width = (int)SystemParameters.PrimaryScreenWidth,
//                Height = (int)SystemParameters.PrimaryScreenHeight
//            };
//        }
//        catch
//        {
//            // 降级到 Forms 方法
//            var screen = System.Windows.Forms.Screen.PrimaryScreen;
//            return new Size
//            {
//                Width = screen.Bounds.Width,
//                Height = screen.Bounds.Height
//            };
//        }
//    }

//    public static void MouseEvent(MouseInfo info)
//    {
//        if (info == null) return;
//        var x = info.Point.X * 65536 / DesktopSize.Width;
//        var y = info.Point.Y * 65536 / DesktopSize.Height;
//        switch (info.MouseMode)
//        {
//            case MouseMode.LeftDown:
//                mouse_event(MOUSEEVENTF_LEFTDOWN, x, y, 0, 0);
//                break;
//            case MouseMode.MiddleDown:
//                mouse_event(MOUSEEVENTF_MIDDLEDOWN, x, y, 0, 0);
//                break;
//            case MouseMode.RightDown:
//                mouse_event(MOUSEEVENTF_RIGHTDOWN, x, y, 0, 0);
//                break;
//            case MouseMode.Move:
//                mouse_event(MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE, x, y, 0, 0);
//                break;
//            case MouseMode.LeftUp:
//                mouse_event(MOUSEEVENTF_LEFTUP, x, y, 0, 0);
//                break;
//            case MouseMode.RightUp:
//                mouse_event(MOUSEEVENTF_RIGHTUP, x, y, 0, 0);
//                break;
//            case MouseMode.MiddleUp:
//                mouse_event(MOUSEEVENTF_MIDDLEUP, x, y, 0, 0);
//                break;
//            case MouseMode.Wheel:
//                // 鼠标滚轮事件
//                mouse_event(MOUSEEVENTF_WHEEL, x, y, info.Point.X, 0);
//                break;
//            default:
//                break;
//        }
//    }
//}

using System.Runtime.InteropServices;
using System.Windows;

using CommonLibrary.Models;

using Size = System.Drawing.Size;

public static class MouseHelper
{
    [DllImport("user32.dll")]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern bool GetPhysicalCursorPos(out POINT lpPoint);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    private const int INPUT_MOUSE = 0;
    private const int MOUSEEVENTF_MOVE = 0x0001;
    private const int MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const int MOUSEEVENTF_LEFTUP = 0x0004;
    private const int MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const int MOUSEEVENTF_RIGHTUP = 0x0010;
    private const int MOUSEEVENTF_MIDDLEDOWN = 0x0020;
    private const int MOUSEEVENTF_MIDDLEUP = 0x0040;
    private const int MOUSEEVENTF_WHEEL = 0x0800;
    private const int MOUSEEVENTF_ABSOLUTE = 0x8000;

    public static Size VirtualScreenSize { get; private set; }

    static MouseHelper()
    {
        VirtualScreenSize = new Size(
            (int)SystemParameters.VirtualScreenWidth,
            (int)SystemParameters.VirtualScreenHeight);
    }

    public static void MouseEvent(MouseInfo info)
    {
        var input = new INPUT { type = INPUT_MOUSE };
        var mi = new MOUSEINPUT();

        // 计算绝对坐标（0~65535）
        int absX = (int)(info.Point.X * 65535);
        int absY = (int)(info.Point.Y * 65535);
        mi.dx = absX;
        mi.dy = absY;
        mi.mouseData = 0;
        mi.dwFlags = MOUSEEVENTF_ABSOLUTE; // 使用绝对坐标

        switch (info.MouseMode)
        {
            case MouseMode.Move:
                mi.dwFlags |= MOUSEEVENTF_MOVE;
                break;
            case MouseMode.LeftDown:
                mi.dwFlags |= MOUSEEVENTF_LEFTDOWN;
                break;
            case MouseMode.LeftUp:
                mi.dwFlags |= MOUSEEVENTF_LEFTUP;
                break;
            case MouseMode.RightUp:
                mi.dwFlags |= MOUSEEVENTF_RIGHTUP;
                break;
            case MouseMode.RightDown:
                mi.dwFlags |= MOUSEEVENTF_RIGHTDOWN;
                break;
            case MouseMode.MiddleUp:
                mi.dwFlags |= MOUSEEVENTF_MIDDLEUP;
                break;
            case MouseMode.MiddleDown:
                mi.dwFlags |= MOUSEEVENTF_MIDDLEDOWN;
                break;
            case MouseMode.Wheel:
                mi.dwFlags |= MOUSEEVENTF_WHEEL;
                mi.mouseData = (uint)info.Point.X; // 假设 WheelDelta 存在
                break;
        }

        input.mi = mi;
        SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
    }
}

[StructLayout(LayoutKind.Sequential)]
public struct INPUT
{
    public int type;
    public MOUSEINPUT mi;
}

[StructLayout(LayoutKind.Sequential)]
public struct MOUSEINPUT
{
    public int dx;
    public int dy;
    public uint mouseData;
    public uint dwFlags;
    public uint time;
    public IntPtr dwExtraInfo;
}
