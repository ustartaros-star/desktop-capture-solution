using System.Runtime.InteropServices;

namespace CommonLibrary.Models;

/// <summary>
/// 键盘类
/// </summary>
public class KeyboardHelper
{
    private const uint KEYEVENTF_KEYDOWN = 0;
    private const uint KEYEVENTF_KEYUP = 1;

    [DllImport("user32.dll", EntryPoint = "keybd_event", SetLastError = true)]
    public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, uint dwExtraInfo);

    internal static void Key(KeyInfo keyInfo)
    {
        if (keyInfo == null) return;

        // 将 0/1 转换为正确的 flags
        uint flags = (keyInfo.DownOrUp == 0) ? KEYEVENTF_KEYDOWN : KEYEVENTF_KEYUP;
        keybd_event((byte)keyInfo.Key, 0, flags, 0);
    }
}
