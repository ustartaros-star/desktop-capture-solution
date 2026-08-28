using System.Net;
using System.Net.Sockets;

using CommonLibrary.Models;

using GeneralTool.CoreLibrary.Interfaces;
using GeneralTool.CoreLibrary.Logs;
using GeneralTool.CoreLibrary.SocketLib;

namespace CommonLibrary.Commons
{
    /// <summary>
    /// 控制服务类，提供一些全局的控制功能，例如应用程序的生命周期管理、全局事件处理等。这个类可以作为一个单例，确保在整个应用程序中只有一个实例存在，并且可以被全局访问。通过ControlService，开发者可以方便地管理应用程序的状态、处理全局事件以及执行一些与应用程序控制相关的操作，从而提高应用程序的可维护性和扩展性。
    /// </summary>
    public class MonitorTcpControlService : IMonitorControlService
    {
        private CancellationTokenSource cts;
        private TcpListener listener;

        private readonly List<RemoteInfo> tcpClients = [];
        public bool Inited { get; private set; }

        private readonly ILog log;

        public MonitorTcpControlService(ILog log = null)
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
            this.log.Info("启动控制服务成功");
        }



        private void AcceptClientThreadMethod()
        {
            while (!this.cts.IsCancellationRequested)
            {
                //接收客户端的连接
                var remotePoint = string.Empty;
                try
                {
                    var tcpClient = this.listener.AcceptTcpClient();
                    remotePoint = tcpClient.Client.RemoteEndPoint + "";
                    var info = new RemoteInfo()
                    {
                        Client = tcpClient,
                        Stream = tcpClient.GetStream(),
                    };
                    this.tcpClients.Add(info);

                    new Thread(this.ExecuteClientAsync) { IsBackground = true }.Start(info);
                    this.log.Info($"控制客户端 [{remotePoint}] 已连接...");
                }
                catch (Exception ex)
                {
                    this.log.Fail($"接收控制客户端出现异常-{remotePoint}:{ex}");
                }
            }
        }



        private void ExecuteClientAsync(object state)
        {
            var client = state as RemoteInfo;
            var remotePoint = client.Client.Client.RemoteEndPoint + "";
            while (!this.cts.IsCancellationRequested)
            {
                if (!client.Client.Connected)
                {
                    this.log.Waring($"控制客户端 [{remotePoint}] 已断开连接");
                    break;
                }

                try
                {
                    var lenBuffer = client.Stream.ReadBytes(4);
                    var len = BitConverter.ToInt32(lenBuffer);
                    if (len <= 0)
                    {
                        this.log.Waring($"控制客户端 [{remotePoint}] 已断开连接");
                        break;
                    }

                    var packBuffer = client.Stream.ReadBytes(len);
                    ControlManager.Add(new ControlPackage(packBuffer));
                }
                catch (Exception ex)
                {
                    this.log.Waring($"控制客户端 [{remotePoint}] 已断开连接");
                    this.log.Fail($"控制客户端-{remotePoint}:{ex}");
                    break;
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
            this.log.Waring("控制服务端已关闭");
        }


    }
}
