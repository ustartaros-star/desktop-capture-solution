using System.Collections.Concurrent;
using System.Net;
using System.Net.WebSockets;

using CommonLibrary.Models;

using GeneralTool.CoreLibrary.Interfaces;
using GeneralTool.CoreLibrary.Logs;

namespace CommonLibrary.Commons;

public class MonitorWebControlService : IMonitorControlService
{
    private CancellationTokenSource cts;
    private HttpListener listener;
    private readonly ConcurrentDictionary<string, WebRemoteInfo> tcpClients = [];

    public bool Inited { get; private set; }

    private readonly ILog log;

    public MonitorWebControlService(ILog log = null)
    {
        log ??= new ConsoleLogInfo();

        this.log = log;
    }

    public void StartMonitorControl(int cameraPort)
    {
        if (this.Inited)
            return;

        this.StopMonitor();

        cts = new CancellationTokenSource();

        ControlManager.Start();
        //生成一个服务端
        this.listener = new HttpListener();
        this.listener.Prefixes.Add($"http://+:{cameraPort}/");

        //设置匿名访问
        this.listener.AuthenticationSchemes = AuthenticationSchemes.Anonymous;
        //开始监听
        this.listener.Start();
        _ = Task.Run(this.AcceptClientThreadMethod);

        this.Inited = true;
        this.log.Info("启动画面服务成功");
    }



    private async Task AcceptClientThreadMethod()
    {
        while (!this.cts.IsCancellationRequested)
        {
            //接收客户端的连接
            var remotePoint = string.Empty;
            try
            {
                var context = await this.listener.GetContextAsync();
                var wsContext = await context.AcceptWebSocketAsync(null);

                var tcpClient = wsContext.WebSocket;
                remotePoint = context.Request.RemoteEndPoint + "";

                var info = new WebRemoteInfo()
                {
                    Client = tcpClient,
                    RemotePoint = remotePoint
                };

                this.tcpClients.TryAdd(remotePoint, info);

                _ = Task.Run(() => this.ExecuteClientAsync(info));
                this.log.Info($"[{remotePoint}] 已连接...");
            }
            catch (Exception ex)
            {
                this.log.Fail($"客户端:{remotePoint}:{ex}");
                this.log.Waring($"[{remotePoint}] 已断开...");
            }
        }
    }

    private async Task ExecuteClientAsync(WebRemoteInfo client)
    {
        var remotePoint = client.RemotePoint + "";

        while (!this.cts.IsCancellationRequested)
        {
            if (client.Client.State == WebSocketState.Closed || client.Client.State == WebSocketState.Aborted)
            {
                this.log.Waring($"客户端 [{remotePoint}] 已断开连接");
                break;
            }


            try
            {
                var headBuffer = await this.WebSocketReceiveAsync(client, 4);
               
                var len = BitConverter.ToInt32(headBuffer);
                if (len <= 0)
                {
                    this.log.Waring($"控制客户端 [{remotePoint}] 已断开连接");
                    break;
                }

                var packBuffer = await this.WebSocketReceiveAsync(client, len);

                ControlManager.Add(new ControlPackage(packBuffer));
            }
            catch (Exception ex)
            {
                this.log.Waring($"控制客户端 [{remotePoint}] 已断开连接");
                this.log.Fail($"控制客户端-{remotePoint}:{ex}");
                break;
            }

        }

        // 清理连接
        try
        {
            if (client.Client.State == WebSocketState.Open)
                await client.Client.CloseAsync(WebSocketCloseStatus.NormalClosure, "服务端关闭", CancellationToken.None);
        }
        catch { }

        this.log.Waring($"{remotePoint}已断开控制服务");
        if (this.tcpClients.Count > 0)
            this.tcpClients.Remove(remotePoint, out _);
    }

    private async Task<byte[]> WebSocketReceiveAsync(WebRemoteInfo client, int len)
    {
        var packBuffer = new byte[len];

        int received = 0;
        while (received < len)
        {
            var segment = new ArraySegment<byte>(packBuffer, received, len - received);
            var result = await client.Client.ReceiveAsync(segment, cts.Token);
            received += result.Count;
            if (result.MessageType == WebSocketMessageType.Close) throw new Exception("已断开连接");
        }

        return packBuffer;
    }

    public void StopMonitor()
    {
        cts?.Cancel();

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
        this.Inited = false;
        this.log.Waring("图像服务已关闭");
    }
}
