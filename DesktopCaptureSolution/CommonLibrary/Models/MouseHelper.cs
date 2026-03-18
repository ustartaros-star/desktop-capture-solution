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

   
    static MouseHelper()
    {
        
    }

   
    public static void MouseEvent(MouseInfo info)
    {
        if (info == null) return;
       
        //缩放分辨率
       var virtualScreenSize = new Size(
           (int)SystemParameters.VirtualScreenWidth,
           (int)SystemParameters.VirtualScreenHeight);

        //真实分辨率

        var pyhcisSize = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Size;

        //将坐标缩放到缩放图中
        var px = info.Point.X * (virtualScreenSize.Width * 1.0 / pyhcisSize.Width);
        var py = info.Point.Y * (virtualScreenSize.Height * 1.0 / pyhcisSize.Height);

        var x = (int)(px * 65535 / virtualScreenSize.Width);
        var y = (int)(py * 65535 / virtualScreenSize.Height);
        switch (info.MouseMode)
        {
            case MouseMode.LeftDown:
                _ = mouse_event(MOUSEEVENTF_LEFTDOWN, x, y, 0, 0);
                break;
            case MouseMode.MiddleDown:
                _ = mouse_event(MOUSEEVENTF_MIDDLEDOWN, x, y, 0, 0);
                break;
            case MouseMode.RightDown:
                _ = mouse_event(MOUSEEVENTF_RIGHTDOWN, x, y, 0, 0);
                break;
            case MouseMode.Move:
                _ = mouse_event(MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE, x, y, 0, 0);
                break;
            case MouseMode.LeftUp:
                _ = mouse_event(MOUSEEVENTF_LEFTUP, x, y, 0, 0);
                break;
            case MouseMode.RightUp:
                _ = mouse_event(MOUSEEVENTF_RIGHTUP, x, y, 0, 0);
                break;
            case MouseMode.MiddleUp:
                _ = mouse_event(MOUSEEVENTF_MIDDLEUP, x, y, 0, 0);
                break;
            case MouseMode.Wheel:
                // 鼠标滚轮事件
                _ = mouse_event(MOUSEEVENTF_WHEEL, x, y, info.Point.X, 0);
                break;
            default:
                break;
        }
    }
}

//using System.Runtime.InteropServices;
//using System.Windows;

//using CommonLibrary.Models;

//using Size = System.Drawing.Size;

//public static class MouseHelper
//{
//    [DllImport("user32.dll")]
//    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

//    private const int INPUT_MOUSE = 0;
//    private const int MOUSEEVENTF_MOVE = 0x0001;
//    private const int MOUSEEVENTF_LEFTDOWN = 0x0002;
//    private const int MOUSEEVENTF_LEFTUP = 0x0004;
//    private const int MOUSEEVENTF_RIGHTDOWN = 0x0008;
//    private const int MOUSEEVENTF_RIGHTUP = 0x0010;
//    private const int MOUSEEVENTF_MIDDLEDOWN = 0x0020;
//    private const int MOUSEEVENTF_MIDDLEUP = 0x0040;
//    private const int MOUSEEVENTF_WHEEL = 0x0800;
//    private const int MOUSEEVENTF_ABSOLUTE = 0x8000;

//    public static Size VirtualScreenSize { get; private set; }

//    static MouseHelper()
//    {

//    }

//    public static void MouseEvent(MouseInfo info)
//    {
//        var input = new INPUT { type = INPUT_MOUSE };
//        var mi = new MOUSEINPUT();

//        //// 如果 info 中包含标准化坐标（0~1），则转换为物理像素
//        //double physicalX = info.Point.X * VirtualScreenSize.Width;
//        //double physicalY = info.Point.Y * VirtualScreenSize.Height;

//        //// 转换为绝对坐标 0~65535
//        //mi.dx = (int)(physicalX * 65535 / VirtualScreenSize.Width);
//        //mi.dy = (int)(physicalY * 65535 / VirtualScreenSize.Height);

//        //缩放分辨率
//        VirtualScreenSize = new Size(
//           (int)SystemParameters.VirtualScreenWidth,
//           (int)SystemParameters.VirtualScreenHeight);

//        //真实分辨率

//        var pyhcisSize = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Size;

//        //将坐标缩放到缩放图中
//        var px = info.Point.X * (VirtualScreenSize.Width * 1.0 / pyhcisSize.Width);
//        var py = info.Point.Y * (VirtualScreenSize.Height * 1.0 / pyhcisSize.Height);



//        mi.dx = (int)(px * 65535 / VirtualScreenSize.Width);
//        mi.dy = (int)(py * 65535 / VirtualScreenSize.Height);
//        if (info.MouseMode == MouseMode.Wheel)
//            mi.mouseData = (uint)info.Point.X; // 用于滚轮
//        mi.dwFlags = MOUSEEVENTF_ABSOLUTE | GetFlag(info.MouseMode);

//        input.mi = mi;
//        SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
//    }

//    private static uint GetFlag(MouseMode mode)
//    {
//        switch (mode)
//        {
//            case MouseMode.Move: return MOUSEEVENTF_MOVE;
//            case MouseMode.LeftDown: return MOUSEEVENTF_LEFTDOWN;
//            case MouseMode.LeftUp: return MOUSEEVENTF_LEFTUP;
//            case MouseMode.RightDown: return MOUSEEVENTF_RIGHTDOWN;
//            case MouseMode.RightUp: return MOUSEEVENTF_RIGHTUP;
//            case MouseMode.MiddleDown: return MOUSEEVENTF_MIDDLEDOWN;
//            case MouseMode.MiddleUp: return MOUSEEVENTF_MIDDLEUP;
//            case MouseMode.Wheel: return MOUSEEVENTF_WHEEL;
//            default: return 0;
//        }
//    }
//}

//[StructLayout(LayoutKind.Sequential)]
//public struct INPUT
//{
//    public int type;
//    public MOUSEINPUT mi;
//}

//[StructLayout(LayoutKind.Sequential)]
//public struct MOUSEINPUT
//{
//    public int dx;
//    public int dy;
//    public uint mouseData;
//    public uint dwFlags;
//    public uint time;
//    public IntPtr dwExtraInfo;
//}