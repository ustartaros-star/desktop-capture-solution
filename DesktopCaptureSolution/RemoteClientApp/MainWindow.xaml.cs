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

        private List<Keys> modifyKeys = new List<Keys>()
        {
            Keys.LWin,
            Keys.RWin,
            Keys.Control,
            Keys.LControlKey,
            Keys.RControlKey,
            Keys.Alt,
            Keys.Shift,
            Keys.ShiftKey,
            Keys.LShiftKey,
            Keys.RShiftKey,
        };
        public MainWindow()
        {
            InitializeComponent();
            this.client.CaptureFrameEvent += this.Client_CaptureFrameEvent;
            this.DesktopImage.KeyDown += this.DesktopImage_KeyDown;
            this.DesktopImage.KeyUp += this.DesktopImage_KeyUp;
        }

        private void DesktopImage_KeyDown(object sender, KeyEventArgs e)
        {
            // 处理你的UI逻辑（比如Ctrl启用绘制）
            if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl)
            {
                this.canMouse = false;
                this.DesktopImage.CanImageDraw = true;
                this.DesktopImage.CanMouseWheel = true;
                this.DesktopImage.CanMoveImage = true;
            }

            // 转发按键按下事件（包括修饰键）
            System.Windows.Forms.Keys winFormsKey =
                (System.Windows.Forms.Keys)KeyInterop.VirtualKeyFromKey(e.Key);

            this.client.Keyboard(winFormsKey, 0);  // 0 = 按下
        }

        private void DesktopImage_KeyUp(object sender, KeyEventArgs e)
        {
            // 处理UI逻辑
            if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl)
            {
                this.canMouse = true;
                this.DesktopImage.CanImageDraw = false;
                this.DesktopImage.CanMouseWheel = false;
                this.DesktopImage.CanMoveImage = false;
            }

            // 转发按键抬起事件（包括修饰键）
            System.Windows.Forms.Keys winFormsKey =
                (System.Windows.Forms.Keys)KeyInterop.VirtualKeyFromKey(e.Key);
            if (modifyKeys.Contains(winFormsKey))
                this.client.Keyboard(winFormsKey, 1);  // 1 = 抬起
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