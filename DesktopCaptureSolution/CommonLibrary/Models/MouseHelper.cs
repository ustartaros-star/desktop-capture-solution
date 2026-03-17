using System.Diagnostics;
using System.Drawing;
using System.Windows;

using ModelLibrary;

using Size = System.Drawing.Size;

namespace CommonLibrary.Models;

internal class MouseHelper
{
    [System.Runtime.InteropServices.DllImport("user32")]
    private static extern int mouse_event(int dwFlags, int dx, int dy, int cButtons, int dwExtraInfo);

    /// <summary>
    /// 移动鼠标
    /// </summary>
    const int MOUSEEVENTF_MOVE = 0x0001; //移动鼠标
    /// <summary>
    /// 模拟鼠标左键按下
    /// </summary>
    const int MOUSEEVENTF_LEFTDOWN = 0x0002;// 模拟鼠标左键按下
    /// <summary>
    /// 模拟鼠标左键抬起
    /// </summary>
    const int MOUSEEVENTF_LEFTUP = 0x0004; //模拟鼠标左键抬起
    /// <summary>
    /// 模拟鼠标右键按下
    /// </summary>
    const int MOUSEEVENTF_RIGHTDOWN = 0x0008;// 模拟鼠标右键按下
    /// <summary>
    /// 模拟鼠标右键抬起
    /// </summary>
    const int MOUSEEVENTF_RIGHTUP = 0x0010;// 模拟鼠标右键抬起
    /// <summary>
    /// 模拟鼠标中键按下
    /// </summary>
    const int MOUSEEVENTF_MIDDLEDOWN = 0x0020;// 模拟鼠标中键按下
    /// <summary>
    /// 模拟鼠标中键抬起
    /// </summary>
    const int MOUSEEVENTF_MIDDLEUP = 0x0040;// 模拟鼠标中键抬起
    /// <summary>
    /// 标示是否采用绝对坐标
    /// </summary>
    const int MOUSEEVENTF_ABSOLUTE = 0x8000; //标示是否采用绝对坐标

    /// <summary>
    /// 鼠标滚轮滚动
    /// </summary>
    const int MOUSEEVENTF_WHEEL = 0x0800;     // 鼠标滚轮滚动
    /// <summary>
    /// 水平滚轮滚动（如果需要）
    /// </summary>
    const int MOUSEEVENTF_HWHEEL = 0x1000;    // 水平滚轮滚动（如果需要）

    public static System.Drawing.Size DesktopSize;
    static MouseHelper()
    {
        DesktopSize = LoadDesktopSize();
    }

    private static Size LoadDesktopSize()
    {
        try
        {
            // 确保在 UI 线程或使用 Dispatcher
            if (System.Windows.Application.Current?.Dispatcher != null)
            {
                return System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    return new Size
                    {
                        Width = (int)SystemParameters.PrimaryScreenWidth,
                        Height = (int)SystemParameters.PrimaryScreenHeight
                    };
                });
            }

            // 后备方案
            return new Size
            {
                Width = (int)SystemParameters.PrimaryScreenWidth,
                Height = (int)SystemParameters.PrimaryScreenHeight
            };
        }
        catch
        {
            // 降级到 Forms 方法
            var screen = System.Windows.Forms.Screen.PrimaryScreen;
            return new Size
            {
                Width = screen.Bounds.Width,
                Height = screen.Bounds.Height
            };
        }
    }

    public static void MouseEvent(MouseInfo info)
    {
        if (info == null) return;
        var x = info.Point.X * 65536 / DesktopSize.Width;
        var y = info.Point.Y * 65536 / DesktopSize.Height;
        switch (info.MouseMode)
        {
            case MouseMode.LeftDown:
                mouse_event(MOUSEEVENTF_LEFTDOWN, x, y, 0, 0);
                break;
            case MouseMode.MiddleDown:
                mouse_event(MOUSEEVENTF_MIDDLEDOWN, x, y, 0, 0);
                break;
            case MouseMode.RightDown:
                mouse_event(MOUSEEVENTF_RIGHTDOWN, x, y, 0, 0);
                break;
            case MouseMode.Move:
                mouse_event(MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE, x, y, 0, 0);
                break;
            case MouseMode.LeftUp:
                mouse_event(MOUSEEVENTF_LEFTUP, x, y, 0, 0);
                break;
            case MouseMode.RightUp:
                mouse_event(MOUSEEVENTF_RIGHTUP, x, y, 0, 0);
                break;
            case MouseMode.MiddleUp:
                mouse_event(MOUSEEVENTF_MIDDLEUP, x, y, 0, 0);
                break;
            case MouseMode.Wheel:
                // 鼠标滚轮事件
                mouse_event(MOUSEEVENTF_WHEEL, x, y, info.Point.X, 0);
                break;
            default:
                break;
        }
    }
}
