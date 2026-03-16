using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Net.Sockets;

using CommonLibrary.Models;

using GeneralTool.CoreLibrary.Interfaces;
using GeneralTool.CoreLibrary.Logs;
using GeneralTool.CoreLibrary.SocketLib;

using ScreenManagerLibrary;

namespace CommonLibrary.Commons
{
    /// <summary>
    /// 控制服务类，提供一些全局的控制功能，例如应用程序的生命周期管理、全局事件处理等。这个类可以作为一个单例，确保在整个应用程序中只有一个实例存在，并且可以被全局访问。通过ControlService，开发者可以方便地管理应用程序的状态、处理全局事件以及执行一些与应用程序控制相关的操作，从而提高应用程序的可维护性和扩展性。
    /// </summary>
    public class MonitorControlService
    {
        private CancellationTokenSource cts;
        private TcpListener listener;

        private readonly List<RemoteInfo> tcpClients = new List<RemoteInfo>();
        public bool Inited { get; private set; }

        private readonly ILog log;
        /// <summary>
        /// 最多6个
        /// </summary>
        private const int maxCpuIDCount = 6;
        /// <summary>
        /// 开始的CPUID号
        /// </summary>
        private const int startCpuIdIndex = 2;

        /// <summary>
        /// 最后的CPUID号
        /// </summary>
        private int lastCpuIndex = 2;


        public MonitorControlService(ILog log = null)
        {
            log ??= new ConsoleLogInfo();

            this.log = log;
        }

        public void StartMonitorControl(int cameraPort)
        {
            if (this.Inited)
                return;

            this.StopMonitor();

            ControlManager.Start();
            cts = new CancellationTokenSource();

            //生成一个服务端
            this.listener = new TcpListener(IPAddress.Any, cameraPort);

            this.listener.Start();
            new Thread(this.AcceptClientThreadMethod) { IsBackground = true }.Start();

            this.Inited = true;
            this.log.Info("StartMonitorControl success");
        }



        private void AcceptClientThreadMethod()
        {
            while (!this.cts.IsCancellationRequested)
            {
                //接收客户端的连接
                try
                {
                    var tcpClient = this.listener.AcceptTcpClient();
                    //this.logServer.Info($"接收到客户的连接->[{tcpClient.Client.RemoteEndPoint}]");
                    var index = lastCpuIndex + 1;
                    if (index > maxCpuIDCount)
                    {
                        index = startCpuIdIndex;
                    }
                    lastCpuIndex = index;

                    var info = new RemoteInfo()
                    {
                        Client = tcpClient,
                        Stream = tcpClient.GetStream(),
                        CpuID = index,
                    };
                    this.tcpClients.Add(info);

                    new Thread(this.ExecuteClientAsync) { IsBackground = true }.Start(info);
                    this.log.Info($"[{info.Client.Client.RemoteEndPoint}] 已连接...");
                }
                catch (Exception ex)
                {
                    this.log.Error($"接收客户端出现异常:{ex}");
                }
            }
        }



        private void ExecuteClientAsync(object state)
        {
            var client = state as RemoteInfo;
            var id = client.CpuID;
            Trace.WriteLine($"设置ID -> {id}");
            CommonExtensions.SetCpuID(id);
            var maxFps = 60;
            var maxWaitTime = 1000 * 1.0 / maxFps;
            while (!this.cts.IsCancellationRequested)
            {
                if (!client.Client.Connected)
                {
                    this.log.Info($"客户端 [{client.Client.Client.RemoteEndPoint}] 已断开连接");
                    break;
                }

                try
                {
                    var lenBuffer = client.Stream.ReadBytes(4);
                    var len = BitConverter.ToInt32(lenBuffer);
                    if (len <= 0)
                    {
                        Thread.Sleep(1);
                        continue;
                    }

                    var packBuffer = client.Stream.ReadBytes(len);
                    ControlManager.Add(new ControlPackage(packBuffer));
                }
                catch (Exception)
                {

                }

            }
            this.tcpClients.Remove(client);
        }


        //[Route(nameof(StopMonitorCamera), "停止图像监控", Method = HttpMethod.POST)]
        public void StopMonitor()
        {
            // this.CameraManager.OrginBitmapEvent -= CameraManager_OrginBitmapEvent;
            cts?.Cancel();

            foreach (var item in this.tcpClients)
            {
                try
                {
                    item.Client.Close();
                    item.Client.Dispose();
                }
                catch (Exception)
                {

                }
            }
            this.tcpClients.Clear();
            if (this.listener != null)
            {
                try
                {
                    this.listener.Stop();
                }
                catch
                {

                }
            }

            ControlManager.Stop();
            this.Inited = false;
        }


    }
}
