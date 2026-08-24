using System.Collections.ObjectModel;
using System.Windows;

using CommonLibrary.Commons;
using CommonLibrary.Models;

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
        private readonly MonitorSerivce desktopSerivce;
        private readonly FileInfoLog log = new("监控服务");
        private readonly ObservableCollection<LogMessageInfo> messages = [];
        public MainWindow()
        {
            InitializeComponent();

            var arr = Enum.GetValues<CaptureMode>();
            this.CaptureModeBox.ItemsSource = arr;
            this.CaptureModeBox.SelectedIndex = 0;

            this.DesktopModeBox.ItemsSource = Enum.GetValues<DesktopMode>();
            this.DesktopModeBox.SelectedIndex = 0;

            this.Par.Lines = this.messages;
            this.log.LogEvent += this.Log_LogEvent;
            this.desktopSerivce = new MonitorSerivce(log);

            Application.Current.DispatcherUnhandledException += this.Current_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += this.CurrentDomain_UnhandledException;
            TaskScheduler.UnobservedTaskException += this.TaskScheduler_UnobservedTaskException;
        }

        private void TaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            this.log?.Error($"线程异常:{e.Exception?.Message}");
            this.log.Fail($"线程任务异常:{e.Exception}");
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            this.log?.Error($"线程异常:{e.ExceptionObject}");
            this.log.Fail($"线程任务异常:{e.ExceptionObject}");
        }

        private void Current_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            this.log?.Error($"线程异常:{e.Exception?.Message}");
            this.log.Fail($"线程任务异常:{e.Exception}");
            e.Handled = true;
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
                var deskMode = (DesktopMode)this.DesktopModeBox.SelectedItem;
                var imgPort = this.PortImgListenValue.Value.ToInt32();
                var controlPort = this.PortControlListenValue.Value.ToInt32();
                this.desktopSerivce.Start(mode, deskMode, imgPort, controlPort,this.H264Box.IsChecked.Value? "E:\\Software\\ffmpeg-9.0.1-full_build-shared" : null);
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

        }
    }
}