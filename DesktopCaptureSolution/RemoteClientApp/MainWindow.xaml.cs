using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using GeneralTool.CoreLibrary.Extensions;

using RemoteClientApp.Commons;

using static RemoteClientApp.Models.Enums;

namespace RemoteClientApp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private RemoteClient client = new();
        public MainWindow()
        {
            InitializeComponent();
            this.client.CaptureFrameEvent += this.Client_CaptureFrameEvent;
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
            }
            else
            {
                this.client.Stop();
                this.SettingWrapPanel.IsEnabled = true;
                this.CaptureButton.Content = "连接设备";
            }
        }


      
        private void DesktopImage_ImageMouseDownEvent(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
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
            this.client.Mouse(info);
        }

        private void DesktopImage_ImageMouseMoveEvent(GeneralTool.CoreLibrary.Models.ImageMouseEventArgs obj)
        {
            var point = this.DesktopImage.CurrentMouseDownPixelPoint.ToDrawPoint();
            var info = new MouseInfo(MouseMode.Move, point);
            this.client.Mouse(info);
        }

        private void DesktopImage_ImageMouseUpEvent(GeneralTool.CoreLibrary.Models.ImageMouseEventArgs e)
        {
            var point = this.DesktopImage.CurrentMouseDownPixelPoint.ToDrawPoint();
            var info = new MouseInfo(MouseMode.LeftUp, point);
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
            this.client.Mouse(info);
        }

        private void DesktopImage_MouseWheelScaleEvent(object sender, GeneralTool.CoreLibrary.Models.ImageScaleEventArgs e)
        {
           
        }

        private void DesktopImage_MouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            var point = this.DesktopImage.CurrentMouseDownPixelPoint.ToDrawPoint();
            var info = new MouseInfo(MouseMode.Wheel, new System.Drawing.Point(e.Delta,0));
            this.client.Mouse(info);
        }
    }
}