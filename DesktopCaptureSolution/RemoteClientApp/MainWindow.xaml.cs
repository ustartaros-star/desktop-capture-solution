using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

using CommonLibrary.FFMpegs;

using GeneralTool.CoreLibrary.Extensions;


using RemoteClientApp.Commons;

using static RemoteClientApp.Models.Enums;

using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MessageBox = System.Windows.MessageBox;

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
        private bool _isProcessing = false;

        public MainWindow()
        {
            InitializeComponent();


            this.client.CaptureFrameEvent += this.Client_CaptureFrameEvent;
            this.client.LostConnectedEvent += this.Client_LostConnectedEvent;
            this.DesktopImage.KeyDown += this.DesktopImage_KeyDown;
            this.DesktopImage.KeyUp += this.DesktopImage_KeyUp;
            this.DesktopImage.MouseLeave += this.DesktopImage_LostFocus;

            AppDomain.CurrentDomain.UnhandledException += this.CurrentDomain_UnhandledException;
            System.Windows.Application.Current.DispatcherUnhandledException += this.Current_DispatcherUnhandledException;
            System.Windows.Forms.Application.ThreadException += this.Application_ThreadException;
            TaskScheduler.UnobservedTaskException += this.TaskScheduler_UnobservedTaskException;
        }


        private void Client_LostConnectedEvent(object sender, EventArgs e)
        {
            this.StopMethod();
        }



        private void TaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            MessageBox.Show(e.Exception + "");
        }

        private void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            MessageBox.Show(e.Exception + "");
        }

        private void Current_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(e.Exception + "");
            e.Handled = true;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            MessageBox.Show(e.ExceptionObject + "");
        }

        private readonly List<Keys> modifyKeys = [
            Keys.Control, Keys.ControlKey, Keys.LControlKey, Keys.RControlKey,
            Keys.LWin,Keys.RWin,
            Keys.Shift,Keys.ShiftKey,Keys.LShiftKey,Keys.RShiftKey,
            Keys.Alt
            ];

        private readonly List<Keys> pressKes = [];
        private void DesktopImage_KeyDown(object sender, KeyEventArgs e)
        {
            // UI逻辑（可根据需要决定是否在重复时执行）
            if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl)
            {
                this.canMouse = false;
                this.DesktopImage.CanImageDraw = true;
                this.DesktopImage.CanMouseWheel = true;
                this.DesktopImage.CanMoveImage = true;
            }


            System.Windows.Forms.Keys winFormsKey = (System.Windows.Forms.Keys)KeyInterop.VirtualKeyFromKey(e.Key);
            if (this.modifyKeys.Contains(winFormsKey))
                this.pressKes.Add(winFormsKey);

            this.client.Keyboard(winFormsKey, 0);
            Trace.WriteLine($"DOWN -> {winFormsKey}");
        }

        private void DesktopImage_KeyUp(object sender, KeyEventArgs e)
        {
            // UI逻辑
            if (e.Key == Key.LeftCtrl || e.Key == Key.RightCtrl)
            {
                this.canMouse = true;
                this.DesktopImage.CanImageDraw = false;
                this.DesktopImage.CanMouseWheel = false;
                this.DesktopImage.CanMoveImage = false;
            }


            System.Windows.Forms.Keys winFormsKey = (System.Windows.Forms.Keys)KeyInterop.VirtualKeyFromKey(e.Key);

            if (modifyKeys.Contains(winFormsKey))
            {
                this.client.Keyboard(winFormsKey, 2);
                this.pressKes.Remove(winFormsKey);
            }
            Trace.WriteLine($"up -> {winFormsKey}");
        }

        private void DesktopImage_LostFocus(object sender, RoutedEventArgs e)
        {
            Trace.WriteLine($"CLEAR -> {pressKes.Count}");
            foreach (var item in this.pressKes)
            {
                this.client.Keyboard(item, 2);
            }
            this.pressKes.Clear();

        }

        private readonly DynamicH264Decoder decoder = new();
        private WriteableBitmap writeable;
        private void Client_CaptureFrameEvent(object sender, byte[] datas)
        {
            //this.Dispatcher.BeginInvoke(() =>
            //{
            try
            {
                if (!StaticPropertys.IsFFMpeg)
                {

                    // 异步更新 UI（不阻塞后台线程）
                    this.Dispatcher.Invoke(() =>
                    {
                        using var ms = new MemoryStream(datas);
                        // var stride = e.Size.Width; // 4 bytes per pixel in BGRA format

                        // 创建 BitmapFrame（会自动根据流格式解码）
                        var frame = BitmapFrame.Create(ms, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

                        // 冻结以便跨线程使用（可选）
                        frame.Freeze();
                        this.DesktopImage.ImageSource = frame;
                    });
                }
                else
                { // 2. 解析头部
                    var span = datas.AsSpan();
                    var width = BitConverter.ToInt32(span[..4]);
                    var height = BitConverter.ToInt32(span.Slice(4, 4));
                    var pixelStep = BitConverter.ToInt32(span.Slice(8, 4));

                    // 3. 解码
                    byte[] buffer = decoder.Decode(span[12..], width, height, pixelStep);
                    if (buffer == null) return;
                    // 始终保存最新帧
                    if (!_isProcessing)
                    {
                        _isProcessing = true;
                        try
                        {
                            var pixelFormat = pixelStep == 3 ? PixelFormats.Bgr24 : PixelFormats.Bgr32;

                            this.Dispatcher.Invoke(() =>
                            {
                                if (this.writeable == null || this.writeable.Width != width || this.writeable.Height != height)
                                {
                                    this.writeable = new WriteableBitmap(width, height, 96, 96, pixelFormat, null);

                                    this.DesktopImage.Source = this.writeable;
                                }
                                //更新
                                this.writeable.WritePixels(new Int32Rect(0, 0, width, height), buffer, this.writeable.BackBufferStride, 0);
                            });

                        }
                        finally
                        {
                            _isProcessing = false;
                        }
                    }
                    else
                    {
                        Trace.WriteLine("丢弃一帧");
                    }

                }

            }
            catch (Exception)
            {
            }
            finally
            {
            }
            //});
        }


        private void CaptureMethod(object sender, RoutedEventArgs e)
        {
            if (this.CaptureButton.Content + "" == "连接设备")
            {
                var ip = this.IPTxt.Text.Trim();
                var imgPort = this.PortImgListenValue.Value.ToInt32();
                var controlPort = this.PortControlListenValue.Value.ToInt32();

                try
                {
                    if (this.H264Box.IsChecked.Value)
                    {
                        StaticPropertys.RootPath = @"E:\Software\ffmpeg-9.0.1-full_build-shared";
                        StaticPropertys.IsFFMpeg = true;
                    }
                    else
                    {
                        StaticPropertys.IsFFMpeg = false;
                    }

                    this.client.Start(ip, imgPort, controlPort);
                    this.SettingWrapPanel.IsEnabled = false;
                    this.CaptureButton.Content = "断开设备";
                    this.connected = true;
                    this.canMouse = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
            else
            {
                this.StopMethod();
            }
        }

        private void StopMethod()
        {
            this.client?.Stop();
            this.Dispatcher.Invoke(() =>
            {
                this.SettingWrapPanel.IsEnabled = true;
                this.CaptureButton.Content = "连接设备";
                this.connected = false;
                this.canMouse = false;
            });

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
            var info = new MouseInfo(MouseMode.Wheel, new System.Drawing.Point(e.ScaleValue.ToInt32(), 0));
            this.client.Mouse(info);
            e.Handled = true;
        }

        private void DesktopImage_MouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {

        }

        private void TxtKeyUp(object sender, KeyEventArgs e)
        {

            Trace.WriteLine("Up");
        }

        private void TxtKeyDown(object sender, KeyEventArgs e)
        {
            Trace.WriteLine("Down");
        }
    }
}