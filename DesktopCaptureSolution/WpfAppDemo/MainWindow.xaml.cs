using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

using ScreenManagerLibrary;
using ScreenManagerLibrary.Models;


namespace WpfAppDemo;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private DesktopCaptureManager desktopCapture = new();
    public MainWindow()
    {
        InitializeComponent();
        var arr = Enum.GetValues<CaptureMode>();
        this.CaptureModeBox.ItemsSource = arr;
        this.CaptureModeBox.SelectedIndex = 0;
        this.desktopCapture.FrameArrived += this.DesktopCapture_FrameArrived;
    }

    private void DesktopCapture_FrameArrived(object sender, ModelLibrary.CaptureFrame e)
    {
        this.Dispatcher.BeginInvoke(() =>
        {
            try
            {
                var stride = e.Size.Width * 4; // 4 bytes per pixel in BGRA format
                var data = new byte[e.Size.Width * e.Size.Height * 4];
                System.Runtime.InteropServices.Marshal.Copy(e.FrameData, data, 0, data.Length);
                var bitmap = BitmapSource.Create(e.Size.Width, e.Size.Height, 96, 96, PixelFormats.Bgra32, null, data, stride);

                bitmap.Freeze();
                this.DesktopImage.Source = bitmap;
            }
            catch (Exception)
            {

                throw;
            }
            finally
            {
                e?.Dispose();
            }
        });
    }

    private void CaptureMethod(object sender, RoutedEventArgs e)
    {
        if (this.CaptureButton.Content + "" == "开始采集")
        {
            var mode = (CaptureMode)this.CaptureModeBox.SelectedItem;
            this.desktopCapture.StartCapture(mode);
            this.CaptureModeBox.IsEnabled = false;
            this.CaptureButton.Content = "停止采集";
        }
        else
        {
            this.desktopCapture.StopCapture();
            this.CaptureModeBox.IsEnabled = true;
            this.CaptureButton.Content = "开始采集";
        }
    }
}