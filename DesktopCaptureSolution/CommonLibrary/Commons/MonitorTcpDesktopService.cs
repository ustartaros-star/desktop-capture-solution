using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;

using CommonLibrary.FFMpegs;
using CommonLibrary.Models;

using GeneralTool.CoreLibrary.Interfaces;
using GeneralTool.CoreLibrary.Logs;
using GeneralTool.CoreLibrary.SocketLib;

using ModelLibrary;

using ScreenManagerLibrary;
using ScreenManagerLibrary.Models;

using Windows.Media.Protection.PlayReady;

namespace CommonLibrary.Commons;

public class MonitorTcpDesktopService : IMonitorDesktopService
{
    private CancellationTokenSource cts;
    private TcpListener listener;
    private ImageCodecInfo encodec;
    private EncoderParameters encoderParameters;
    private readonly ConcurrentDictionary<string,RemoteInfo> tcpClients = [];
    private readonly DesktopCaptureManager desktopCapture = new();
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

    /// <summary>
    /// 图像数据缓存
    /// </summary>

    private byte[] cacheBuffer;
    public MonitorTcpDesktopService(ILog log = null)
    {
        log ??= new ConsoleLogInfo();

        this.log = log;
    }

    public void StartMonitorCamera(int cameraPort, CaptureMode mode = CaptureMode.Auto)
    {
        if (this.Inited)
            return;

        this.StopMonitorCamera();

        this.encodec ??= CommonExtensions.GetEncoderInfo("image/jpeg");

        if (this.encoderParameters == null)
        {
            // 设置压缩质量
            this.encoderParameters = new EncoderParameters(1);
            encoderParameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Compression, 50);
        }


        cts = new CancellationTokenSource();

        //生成一个服务端
        this.listener = new TcpListener(IPAddress.Any, cameraPort);

        this.listener.Start();
        new Thread(this.AcceptClientThreadMethod) { IsBackground = true }.Start();
        //this.listener.BeginAcceptTcpClient(this.AcceptClientMethod, null);
        //this.CameraManager.OrginBitmapEvent += CameraManager_OrginBitmapEvent;
        this.desktopCapture.FrameArrived += this.DesktopCapture_FrameArrived;
        this.desktopCapture.StartCapture(mode);
        this.Inited = true;
        this.log.Info("启动画面服务成功");
    }

    private void DesktopCapture_FrameArrived(object sender, ModelLibrary.CaptureFrame e)
    {
        //发送图片
        try
        {
            if (this.tcpClients.Count > 0)
            {
                if (StaticPropertys.IsFFMpeg)
                {
                    //如果为h264直接同步发送给客户端
                    var buffer = CommonExtensions.CompressBitmapToPngAndDeflateByH264FFMpeg(e);

                    var removes = new List<string>();
                   
                   
                    foreach (var item in this.tcpClients)
                    {
                        if(!item.Value.Client.Connected)
                        {
                            removes.Add(item.Key);
                            continue;
                        }
                        SendBufferByH264(item.Value, e, buffer);

                    }

                    if (removes.Count > 0)
                    {
                        foreach (var item in removes)
                        {
                            this.tcpClients.TryRemove(item, out _);
                        }
                    }
                    removes.Clear();

                }
                else
                {
                    var buffer = CommonExtensions.CompressBitmapToPngAndDeflate(e, this.encodec, this.encoderParameters);
                    this.cacheBuffer = buffer;
                }

            }

        }
        catch (Exception)
        {

        }
        finally
        {
            e.Dispose();
        }
    }

    private static void SendBufferByH264(RemoteInfo client, CaptureFrame e, byte[] buffer)
    {
        int len = buffer.Length + 4 + 4 + 4; //多加12个字节
       
        byte[] lengthBytes = BitConverter.GetBytes(len);
        client.Stream.Write(lengthBytes, 0, lengthBytes.Length);

        if (StaticPropertys.IsFFMpeg)
        {
            //发送头部信息
            var width = e.Size.Width;
            var height = e.Size.Height;
            var wBuf = BitConverter.GetBytes(width);
            var hBuf = BitConverter.GetBytes(height);
            var stepBuf = BitConverter.GetBytes(e.FrameStep);
            client.Stream.Write(wBuf);
            client.Stream.Write(hBuf);
            client.Stream.Write(stepBuf);
        }

        // 发送图片数据
        client.Stream.Write(buffer, 0, buffer.Length);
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
                //this.logServer.Info($"接收到客户的连接->[{tcpClient.Client.RemoteEndPoint}]");
                var index = lastCpuIndex + 1;
                if (index > maxCpuIDCount)
                {
                    index = startCpuIdIndex;
                }
                lastCpuIndex = index;

                remotePoint = tcpClient.Client.RemoteEndPoint + "";
                var info = new RemoteInfo()
                {
                    Client = tcpClient,
                    Stream = tcpClient.GetStream(),
                    CpuID = index,
                };
                this.tcpClients.TryAdd(remotePoint,info);

                //向客户端发送尺寸信息
                //this.SendDesktopSize(info);

                if (!StaticPropertys.IsFFMpeg)
                    new Thread(this.ExecuteClientAsync) { IsBackground = true }.Start(info);
                this.log.Info($"[{remotePoint}] 已连接...");
            }
            catch (Exception ex)
            {
                this.log.Fail($"客户端:{remotePoint}:{ex}");
                this.log.Waring($"[{remotePoint}] 已断开...");
            }
        }
    }

    private void ExecuteClientAsync(object state)
    {
        var client = state as RemoteInfo;
        var remotePoint = client.Client.Client.RemoteEndPoint + "";
        var id = client.CpuID;
        Trace.WriteLine($"设置ID -> {id}");
        CommonExtensions.SetCpuID(id);
        var maxFps = 60;
        var maxWaitTime = 1000 * 1.0 / maxFps;
        while (!this.cts.IsCancellationRequested)
        {
            if (!client.Client.Connected)
            {
                this.log.Waring($"客户端 [{remotePoint}] 已断开连接");
                break;
            }
            if (this.cacheBuffer == null) continue;

            client.Stopwatch.Restart();
            try
            {
                var buffer = this.cacheBuffer;
                int len = buffer.Length;
               
                byte[] lengthBytes = BitConverter.GetBytes(len);
                client.Stream.Write(lengthBytes, 0, lengthBytes.Length);

                // 发送图片数据
                client.Stream.Write(buffer, 0, buffer.Length);
            }
            catch (Exception ex)
            {
                this.log.Fail($"客户端:{remotePoint}:{ex}");
                this.log.Waring($"客户端 [{remotePoint}] 已断开连接");
                break;
            }
            finally
            {
            }
            client.Stopwatch.Stop();
            //强制发送帧率为60fps
            var waitTime = maxWaitTime - client.Stopwatch.ElapsedMilliseconds - 1;
            if (waitTime > 0)
            {
                Thread.Sleep(TimeSpan.FromMilliseconds(waitTime));
            }
        }
        if (this.tcpClients.Count > 0)
            this.tcpClients.TryRemove(remotePoint,out _);
    }

  


    //[Route(nameof(StopMonitorCamera), "停止图像监控", Method = HttpMethod.POST)]
    public void StopMonitorCamera()
    {
        // this.CameraManager.OrginBitmapEvent -= CameraManager_OrginBitmapEvent;
        cts?.Cancel();

        foreach (var item in this.tcpClients)
        {
            try
            {
                item.Value.Client.Close();
                item.Value.Client.Dispose();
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
        this.desktopCapture?.StopCapture();
        this.desktopCapture.FrameArrived -= this.DesktopCapture_FrameArrived;
        this.Inited = false;
        this.log.Waring("图像服务已关闭");
    }



}
