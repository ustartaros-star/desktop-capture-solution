using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

using GeneralTool.CoreLibrary.Extensions;


using RemoteClientApp.Commons;

using static RemoteClientApp.Models.Enums;

using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace RemoteClientApp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly RemoteClient client = new();
        private bool connected;
        private bool canMouse;
        private HashSet<Key> _pressedModifiers = new HashSet<Key>();
        private HashSet<Key> _pressedKeys = new HashSet<Key>();

        // 定义修饰键列表
        private readonly HashSet<Key> _modifierKeys = new HashSet<Key>
        {
            Key.LeftCtrl, Key.RightCtrl,
            Key.LeftAlt, Key.RightAlt,
            Key.LeftShift, Key.RightShift,
            Key.LWin, Key.RWin  // Windows键
        };

        public MainWindow()
        {
            InitializeComponent();
            this.client.CaptureFrameEvent += this.Client_CaptureFrameEvent;
            this.DesktopImage.KeyDown += this.DesktopImage_KeyDown;
            this.DesktopImage.KeyUp += this.DesktopImage_KeyUp;
        }

        private void DesktopImage_KeyUp(object sender, KeyEventArgs e)
        {
            if (_modifierKeys.Contains(e.Key))
            {
                _pressedModifiers.Remove(e.Key);

                // 更新UI状态
                if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl)
                {
                    this.canMouse = true;
                    this.DesktopImage.CanImageDraw = false;
                    this.DesktopImage.CanMouseWheel = false;
                    this.DesktopImage.CanMoveImage = false;
                }
            }
            else
            {
                // 普通键抬起
                if (_pressedKeys.Contains(e.Key))
                {
                    _pressedKeys.Remove(e.Key);
                    SendKeyWithModifiers(e.Key, isDown: false);
                }
            }
        }

        private void DesktopImage_KeyDown(object sender, KeyEventArgs e)
        {
            // 记录按键状态
            if (_modifierKeys.Contains(e.Key))
            {
                _pressedModifiers.Add(e.Key);

                // 更新UI状态（如果是Ctrl）
                if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl)
                {
                    this.canMouse = false;
                    this.DesktopImage.CanImageDraw = true;
                    this.DesktopImage.CanMouseWheel = true;
                    this.DesktopImage.CanMoveImage = true;
                }

                e.Handled = true;
                return;
            }

            // 如果是普通键，且没有被处理过
            if (!_pressedKeys.Contains(e.Key))
            {
                _pressedKeys.Add(e.Key);

                // 发送完整的按键事件（包含所有当前按下的修饰键）
                SendKeyWithModifiers(e.Key, isDown: true);
            }
        }


        private void SendKeyWithModifiers(Key key, bool isDown)
        {
            // 转换为WinForms键值
            System.Windows.Forms.Keys targetKey =
                (System.Windows.Forms.Keys)KeyInterop.VirtualKeyFromKey(key);

            // 获取当前所有按下的修饰键
            var activeModifiers = GetActiveModifiers();

            // 发送按键事件
            if (isDown)
            {
                // 按下：先按修饰键，再按目标键
                SendModifiers(activeModifiers, isDown: true);
                this.client.Keyboard(targetKey, 0);  // 0=按下
            }
            else
            {
                // 抬起：先抬目标键，再抬修饰键
                this.client.Keyboard(targetKey, 1);  // 1=抬起
                SendModifiers(activeModifiers, isDown: false);
            }
        }

        private List<System.Windows.Forms.Keys> GetActiveModifiers()
        {
            var modifiers = new List<System.Windows.Forms.Keys>();

            foreach (var key in _pressedModifiers)
            {
                switch (key)
                {
                    case Key.LeftCtrl:
                        modifiers.Add(System.Windows.Forms.Keys.LControlKey);
                        break;
                    case Key.RightCtrl:
                        modifiers.Add(System.Windows.Forms.Keys.RControlKey);
                        break;
                    case Key.LeftAlt:
                        modifiers.Add(System.Windows.Forms.Keys.LMenu);  // Alt的WinForms名称是Menu
                        break;
                    case Key.RightAlt:
                        modifiers.Add(System.Windows.Forms.Keys.RMenu);
                        break;
                    case Key.LeftShift:
                        modifiers.Add(System.Windows.Forms.Keys.LShiftKey);
                        break;
                    case Key.RightShift:
                        modifiers.Add(System.Windows.Forms.Keys.RShiftKey);
                        break;
                    case Key.LWin:
                        modifiers.Add(System.Windows.Forms.Keys.LWin);
                        break;
                    case Key.RWin:
                        modifiers.Add(System.Windows.Forms.Keys.RWin);
                        break;
                }
            }

            return modifiers;
        }

        private void SendModifiers(List<System.Windows.Forms.Keys> modifiers, bool isDown)
        {
            byte flag = (byte)(isDown ? 0 : 1);  // 0=按下, 1=抬起

            // 按顺序发送（按下时顺序无所谓，抬起时最好反序）
            if (isDown)
            {
                foreach (var mod in modifiers)
                {
                    this.client.Keyboard(mod, 0);
                }
            }
            else
            // 抬起时反序发送，更符合键盘事件顺序
            {
                for (int i = modifiers.Count - 1; i >= 0; i--)
                {
                    this.client.Keyboard(modifiers[i], 1);
                }
            }
        }

        private void Client_CaptureFrameEvent(object sender, Models.CaptureFrame e)
        {
            this.Dispatcher.Invoke(() =>
            {
                try
                {
                    using var ms = new MemoryStream(e.FrameBuf);
                    var stride = e.Size.Width; // 4 bytes per pixel in BGRA format

                    // 创建 BitmapFrame（会自动根据流格式解码）
                    var frame = BitmapFrame.Create(ms, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

                    // 冻结以便跨线程使用（可选）
                    frame.Freeze();
                    this.DesktopImage.ImageSource = frame;
                }
                catch (Exception)
                {

                    throw;
                }
                finally
                {
                    Thread.Sleep(10);
                }
            });
        }

        private void CaptureMethod(object sender, RoutedEventArgs e)
        {
            if (this.CaptureButton.Content + "" == "连接设备")
            {
                var ip = this.IPTxt.Text.Trim();
                var imgPort = this.PortImgListenValue.Value.ToInt32();
                var controlPort = this.PortControlListenValue.Value.ToInt32();

                this.client.Start(ip, imgPort, controlPort);
                this.SettingWrapPanel.IsEnabled = false;
                this.CaptureButton.Content = "断开设备";
                this.connected = true;
                this.canMouse = true;
            }
            else
            {
                this.client.Stop();
                this.SettingWrapPanel.IsEnabled = true;
                this.CaptureButton.Content = "连接设备";
                this.connected = false;
                this.canMouse = false;
            }
        }


        private MouseInfo prevDownInfo;
        private void DesktopImage_ImageMouseDownEvent(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!canMouse) return;

            if (!this.connected) return;
            var point = this.DesktopImage.CurrentMouseDownPixelPoint.ToDrawPoint();
            var info = new MouseInfo(MouseMode.LeftDown, point);
            if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                info.MouseMode = MouseMode.LeftDown;
            }
            else if (e.RightButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                info.MouseMode = MouseMode.RightDown;
            }
            else if (e.MiddleButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                info.MouseMode = MouseMode.MiddleDown;
            }
            this.prevDownInfo = info;
            this.client.Mouse(info);
        }

        private void DesktopImage_ImageMouseMoveEvent(GeneralTool.CoreLibrary.Models.ImageMouseEventArgs obj)
        {
            if (!canMouse) return;
            if (!this.connected) return;
            var point = this.DesktopImage.CurrentMouseDownPixelPoint.ToDrawPoint();
            var info = new MouseInfo(MouseMode.Move, point);
            this.client.Mouse(info);
        }

        private void DesktopImage_ImageMouseUpEvent(GeneralTool.CoreLibrary.Models.ImageMouseEventArgs e)
        {
            if (!canMouse) return;

            if (!this.connected) return;
            var point = this.DesktopImage.CurrentMouseDownPixelPoint.ToDrawPoint();
            var info = new MouseInfo(MouseMode.LeftUp, point);
            if (this.prevDownInfo != null)
            {
                switch (this.prevDownInfo.MouseMode)
                {
                    case MouseMode.LeftDown:
                        info.MouseMode = MouseMode.LeftUp;
                        break;
                    case MouseMode.MiddleDown:
                        info.MouseMode = MouseMode.MiddleUp;
                        break;
                    case MouseMode.RightDown:
                        info.MouseMode = MouseMode.RightUp;
                        break;

                }
            }
            else
            {
                if (e.LeftButton == System.Windows.Input.MouseButtonState.Released)
                {
                    info.MouseMode = MouseMode.LeftUp;
                }
                else if (e.RightButton == System.Windows.Input.MouseButtonState.Released)
                {
                    info.MouseMode = MouseMode.RightUp;
                }
                else if (e.MiddleButton == System.Windows.Input.MouseButtonState.Released)
                {
                    info.MouseMode = MouseMode.MiddleUp;
                }
            }

            this.client.Mouse(info);
        }

        private void DesktopImage_MouseWheelScaleEvent(object sender, GeneralTool.CoreLibrary.Models.ImageScaleEventArgs e)
        {
            if (!canMouse) return;
            if (!this.connected) return;
            var point = this.DesktopImage.CurrentMouseDownPixelPoint.ToDrawPoint();
            var info = new MouseInfo(MouseMode.Wheel, new System.Drawing.Point(e.ScaleValue.ToInt32(), 0));
            this.client.Mouse(info);
            e.Handled = true;
        }

        private void DesktopImage_MouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            
        }
    }
}