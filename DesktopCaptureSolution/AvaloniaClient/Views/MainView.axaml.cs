using System;
using System.IO;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

using AvaloniaClient.Commons;

namespace AvaloniaClient.Views;

public partial class MainView : UserControl
{
    private readonly RemoteCaptureClient client = new();
    private bool connected;
    private bool canMouse;

    public MainView()
    {
        InitializeComponent();

        this.client.FrameEvent += this.Client_CaptureFrameEvent;
    }

    private void Client_CaptureFrameEvent(object sender, byte[] datas)
    {
        using var ms = new MemoryStream(datas);
        // 直接通过流创建Bitmap（自动解码）
        var bitmap = new Avalonia.Media.Imaging.Bitmap(ms);
        // 将UI操作调度到UI线程
        Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
        {
            try
            {
                // 将Bitmap赋值给Image控件
                this.DesktopImage.Source = bitmap;
            }
            catch (Exception)
            {
                // 可根据实际需求处理异常，例如记录日志或显示占位图
                throw;
            }
        });
    }

    private void CaptureMethod(object sender, RoutedEventArgs e)
    {
        if (this.CaptureButton.Content + "" == "连接设备")
        {
            var ip = this.IPTxt.Text.Trim();
            var imgPort = (int)this.PortImgListenValue.Value;
            var controlPort = (int)this.PortControlListenValue.Value;

            try
            {
                this.client.Start(ip, imgPort);
                this.SettingWrapPanel.IsEnabled = false;
                this.CaptureButton.Content = "断开设备";
                this.connected = true;
                this.canMouse = true;
            }
            catch (Exception ex)
            {
                
            }
        }
        else
        {
            this.StopMethod();
        }
    }

    private void StopMethod()
    {
        this.client?.Close();
        Avalonia.Threading.Dispatcher.UIThread.Invoke(() =>
        {
            this.SettingWrapPanel.IsEnabled = true;
            this.CaptureButton.Content = "连接设备";
            this.connected = false;
            this.canMouse = false;
        });
    }
}
