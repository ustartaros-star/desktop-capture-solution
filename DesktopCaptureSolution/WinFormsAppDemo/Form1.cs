using System.Runtime.InteropServices;

using ModelLibrary;

using ScreenManagerLibrary;
using ScreenManagerLibrary.Models;

namespace WinFormsAppDemo
{
    public partial class Form1 : Form
    {
        private readonly DesktopCaptureManager desktopCapture = new();
        public Form1()
        {
            InitializeComponent();
            var arr = Enum.GetValues<CaptureMode>();
            this.CaptureModeBox.DataSource = arr;
            this.CaptureModeBox.SelectedIndex = 0;
            this.desktopCapture.FrameArrived += this.DesktopCapture_FrameArrived;
        }

        private void DesktopCapture_FrameArrived(object sender, ModelLibrary.CaptureFrame e)
        {
            //var data = new byte[e.Size.Width * e.Size.Height * e.FrameStep];
            //Marshal.Copy(e.FrameData, data, 0, data.Length);
            //var count = data.Where(f => f > 0).Count(); //这里可以调试看看数据是否正确,结果却是0，说明数据没有正确拷贝过来
            //e.Dispose();
            var bitmap = new Bitmap(e.Size.Width, e.Size.Height);
            var dataBitmap = bitmap.LockBits(new Rectangle(Point.Empty, e.Size), System.Drawing.Imaging.ImageLockMode.ReadWrite, bitmap.PixelFormat);

            Win32API.CopyMemory(dataBitmap.Scan0, e.FrameData, e.Size.Width * e.Size.Height * e.FrameStep);
            bitmap.UnlockBits(dataBitmap);
            this.BeginInvoke(() =>
            {

                this.pictureBox1.Image?.Dispose();
                this.pictureBox1.Image = bitmap;
                //bitmap.Dispose();
                e.Dispose();
            });
        }


        private void CaptureButton_Click(object sender, EventArgs e)
        {
            if (this.CaptureButton.Text == "开始采集")
            {
                var mode = (CaptureMode)this.CaptureModeBox.SelectedItem;
                this.desktopCapture.StartCapture(mode);
                this.CaptureModeBox.Enabled = false;
                this.CaptureButton.Text = "停止采集";
            }
            else
            {
                this.desktopCapture.StopCapture();
                this.CaptureModeBox.Enabled = true;
                this.CaptureButton.Text = "开始采集";
            }
        }
    }
}
