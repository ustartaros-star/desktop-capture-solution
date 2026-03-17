using System.Runtime.InteropServices;

namespace CommonLibrary.Models;

/// <summary>
/// 键盘类
/// </summary>
public class KeyboardHelper
{
    private const uint KEYEVENTF_KEYUP = 2;

    /// <summary>
    /// 获取虚拟键的状态。
    /// </summary>
    /// <param name="nVirtKey">虚拟键码。</param>
    /// <returns>虚拟键的状态。</returns>
    [DllImport("user32.dll")]
    private extern static int GetKeyState(int nVirtKey);


    /// <summary>
    /// 
    /// </summary>
    /// <param name="bVk">按键的虚拟键值</param>
    /// <param name="bScan">扫描码，一般不用设置，用 0 代替就行</param>
    /// <param name="dwFlags">如果为 keydown 则置 0 即可，如果为 keyup 则设成"KEYEVENTF_KEYUP"；</param>
    /// <param name="dwExtraInfo">一般也是置 0 即可</param>
    [DllImport("user32.dll", EntryPoint = "keybd_event", SetLastError = true)]
    public static extern void keybd_event(Keys bVk, byte bScan, uint dwFlags, uint dwExtraInfo);

  

    internal static void Key(KeyInfo keyInfo)
    {
        if (keyInfo == null) return;
        keybd_event(keyInfo.Key, 0, keyInfo.DownOrUp, 0);
    }
}
