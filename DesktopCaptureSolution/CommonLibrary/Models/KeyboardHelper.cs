using System.Runtime.InteropServices;

namespace CommonLibrary.Models;

/// <summary>
/// 键盘类
/// </summary>
public class KeyboardHelper
{
    private const uint KEYEVENTF_KEYDOWN = 0;
    private const uint KEYEVENTF_KEYUP = 2;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, uint dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    // 保存修饰键状态，防止丢失
    private static HashSet<Keys> _modifierState = new HashSet<Keys>();

    /// <summary>
    /// 发送键盘事件（支持组合键）
    /// </summary>
    /// <param name="key">按键</param>
    /// <param name="isDown">true=按下, false=抬起</param>
    /// <param name="modifiers">同时按下的修饰键</param>
    public static void SendKey(Keys key, bool isDown, params Keys[] modifiers)
    {
        if (isDown)
        {
            // 按下修饰键（如果还没按下）
            foreach (var mod in modifiers)
            {
                if (!_modifierState.Contains(mod))
                {
                    keybd_event((byte)mod, 0, KEYEVENTF_KEYDOWN, 0);
                    _modifierState.Add(mod);
                }
            }

            // 按下目标键
            keybd_event((byte)key, 0, KEYEVENTF_KEYDOWN, 0);
        }
        else
        {
            // 抬起目标键
            keybd_event((byte)key, 0, KEYEVENTF_KEYUP, 0);

            // 抬起修饰键
            foreach (var mod in modifiers)
            {
                if (_modifierState.Contains(mod))
                {
                    keybd_event((byte)mod, 0, KEYEVENTF_KEYUP, 0);
                    _modifierState.Remove(mod);
                }
            }
        }
    }


    internal static void SendKey(KeyInfo keyInfo)
    {
        SendKey(keyInfo.Key, keyInfo.DownOrUp == 0);
    }

    /// <summary>
    /// 简化的方法，自动处理修饰键状态
    /// </summary>
    public static void SendKey(Keys key, bool isDown)
    {
        // 获取系统当前的修饰键状态
        var activeModifiers = GetCurrentModifiers();
        SendKey(key, isDown, activeModifiers.ToArray());
    }

    private static List<Keys> GetCurrentModifiers()
    {
        var modifiers = new List<Keys>();

        if ((GetAsyncKeyState((int)Keys.LControlKey) & 0x8000) != 0)
            modifiers.Add(Keys.LControlKey);
        if ((GetAsyncKeyState((int)Keys.RControlKey) & 0x8000) != 0)
            modifiers.Add(Keys.RControlKey);
        if ((GetAsyncKeyState((int)Keys.LMenu) & 0x8000) != 0)
            modifiers.Add(Keys.LMenu);
        if ((GetAsyncKeyState((int)Keys.RMenu) & 0x8000) != 0)
            modifiers.Add(Keys.RMenu);
        if ((GetAsyncKeyState((int)Keys.LShiftKey) & 0x8000) != 0)
            modifiers.Add(Keys.LShiftKey);
        if ((GetAsyncKeyState((int)Keys.RShiftKey) & 0x8000) != 0)
            modifiers.Add(Keys.RShiftKey);

        return modifiers;
    }

    /// <summary>
    /// 发送完整的组合键（如Ctrl+C）
    /// </summary>
    public static void SendCombination(Keys modifier, Keys key)
    {
        SendKey(key, true, modifier);
        SendKey(key, false, modifier);
    }

    /// <summary>
    /// 发送多个修饰键的组合（如Ctrl+Alt+Del）
    /// </summary>
    public static void SendComplexCombination(Keys key, params Keys[] modifiers)
    {
        SendKey(key, true, modifiers);
        SendKey(key, false, modifiers);
    }

}
