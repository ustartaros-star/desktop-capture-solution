using System.Collections.ObjectModel;
using System.Windows;

using CommonLibrary.Commons;

using GeneralTool.CoreLibrary.Extensions;
using GeneralTool.CoreLibrary.Logs;
using GeneralTool.CoreLibrary.Models;

using ScreenManagerLibrary.Models;

namespace DesktopRemoteServerApp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MoinitorSerivce desktopSerivce;
        private readonly FileInfoLog log = new FileInfoLog("监控服务");
        private ObservableCollection<LogMessageInfo> messages = [];
        public MainWindow()
        {
            InitializeComponent();

            var arr = Enum.GetValues<CaptureMode>();
            this.CaptureModeBox.ItemsSource = arr;
            this.CaptureModeBox.SelectedIndex = 0;
            this.Par.Lines = this.messages;
            this.log.LogEvent += this.Log_LogEvent;
            this.desktopSerivce = new MoinitorSerivce(log);
        }

        private void Log_LogEvent(object sender, GeneralTool.CoreLibrary.Models.LogMessageInfo e)
        {
            try
            {
                this.messages.Add(e);
            }
            catch (Exception)
            {

            }
        }

        private void CaptureMethod(object sender, RoutedEventArgs e)
        {
            if (this.CaptureButton.Content + "" == "开始采集")
            {
                var mode = (CaptureMode)this.CaptureModeBox.SelectedItem;
                var imgPort = this.PortImgListenValue.Value.ToInt32();
                var controlPort = this.PortControlListenValue.Value.ToInt32();
                this.desktopSerivce.Start(mode, imgPort, controlPort);
                this.SettingWrapPanel.IsEnabled = false;
                this.CaptureButton.Content = "停止采集";
            }
            else
            {
                this.desktopSerivce.Stop();
                this.SettingWrapPanel.IsEnabled = true;
                this.CaptureButton.Content = "开始采集";
            }

        }

        private void CaptureButton_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var ee = e.LeftButton == System.Windows.Input.MouseButtonState.Pressed;
        }
    }
}