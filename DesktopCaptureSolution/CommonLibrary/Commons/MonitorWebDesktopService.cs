using System.Diagnostics;
using System.Drawing.Imaging;
using System.Net;
using System.Net.WebSockets;

using CommonLibrary.Models;

using GeneralTool.CoreLibrary.Interfaces;
using GeneralTool.CoreLibrary.Logs;

using ScreenManagerLibrary;
using ScreenManagerLibrary.Models;

namespace CommonLibrary.Commons
{
    public class MonitorWebDesktopService : IMonitorDesktopService
    {
        private CancellationTokenSource cts;
        private HttpListener listener;
        private ImageCodecInfo encodec;
        private EncoderParameters encoderParameters;
        private readonly List<WebRemoteInfo> tcpClients = [];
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

        public MonitorWebDesktopService(ILog log = null)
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
            this.listener = new HttpListener();
            this.listener.Prefixes.Add($"http://+:{cameraPort}/");

            //设置匿名访问
            this.listener.AuthenticationSchemes = AuthenticationSchemes.Anonymous;
            //开始监听
            this.listener.Start();
            _ = Task.Run(this.AcceptClientThreadMethod);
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
                    using var map = new Bitmap(e.Size.Width, e.Size.Height, e.Size.Width * e.FrameStep, System.Drawing.Imaging.PixelFormat.Format32bppRgb, e.FrameData);
                    var buffer = CommonExtensions.CompressBitmapToPngAndDeflate(map, this.encodec, this.encoderParameters);
                    this.cacheBuffer = buffer;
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
                    //this.logServer.Info($"接收到客户的连接->[{tcpClient.Client.RemoteEndPoint}]");
                    var index = lastCpuIndex + 1;
                    if (index > maxCpuIDCount)
                    {
                        index = startCpuIdIndex;
                    }
                    lastCpuIndex = index;

                    remotePoint = wsContext.RequestUri + "";
                    var info = new WebRemoteInfo()
                    {
                        Client = tcpClient,
                        CpuID = index,
                        RemotePoint = remotePoint
                    };

                    this.tcpClients.Add(info);

                    //向客户端发送尺寸信息
                    //this.SendDesktopSize(info);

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

        private void SendDesktopSize(RemoteInfo info)
        {
            var size = this.desktopCapture.CaptureSize;
            byte[] xBuf = BitConverter.GetBytes(size.Width);
            byte[] yBuf = BitConverter.GetBytes(size.Height);

            // 创建目标数组
            byte[] result = new byte[xBuf.Length + yBuf.Length];

            // 复制数据
            Buffer.BlockCopy(xBuf, 0, result, 0, xBuf.Length);
            Buffer.BlockCopy(yBuf, 0, result, xBuf.Length, yBuf.Length);

            var lenBuf = BitConverter.GetBytes(result.Length);
            info.Stream.Write(lenBuf);
            info.Stream.Write(result);
        }

        private async Task ExecuteClientAsync(WebRemoteInfo client)
        {
            var remotePoint = client.RemotePoint + "";
            var id = client.CpuID;
            Trace.WriteLine($"设置ID -> {id}");
            CommonExtensions.SetCpuID(id);
            var maxFps = 60;
            var maxWaitTime = 1000 * 1.0 / maxFps;
            while (!this.cts.IsCancellationRequested)
            {
                if (client.Client.State != WebSocketState.Open)
                {
                    this.log.Waring($"客户端 [{remotePoint}] 已断开连接");
                    break;
                }
                if (this.cacheBuffer == null) continue;

                client.Stopwatch.Restart();
                try
                {
                    var buffer = this.cacheBuffer;
                    // 将长度头与图像数据合并为一个数组
                    byte[] lengthBytes = BitConverter.GetBytes(buffer.Length);
                    byte[] combined = new byte[lengthBytes.Length + buffer.Length];
                    Buffer.BlockCopy(lengthBytes, 0, combined, 0, lengthBytes.Length);
                    Buffer.BlockCopy(buffer, 0, combined, lengthBytes.Length, buffer.Length);

                    // 一次性发送合并后的数据
                    await client.Client.SendAsync(combined, WebSocketMessageType.Binary, true, this.cts.Token);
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
                    try
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(waitTime), this.cts.Token);
                    }
                    catch (Exception)
                    {
                    }
                }
            }

            // 清理连接
            try
            {
                if (client.Client.State == WebSocketState.Open)
                    await client.Client.CloseAsync(WebSocketCloseStatus.NormalClosure, "服务端关闭", CancellationToken.None);
            }
            catch { }

            if (this.tcpClients.Count > 0)
                this.tcpClients.Remove(client);
        }

        //[Route(nameof(StopMonitorCamera), "停止图像监控", Method = HttpMethod.POST)]
        public void StopMonitorCamera()
        {
            // this.CameraManager.OrginBitmapEvent -= CameraManager_OrginBitmapEvent;
            cts?.Cancel();

            if (this.tcpClients.Count > 0)
            {
                foreach (var item in this.tcpClients)
                {
                    try
                    {
                        item.Client.CloseAsync(WebSocketCloseStatus.NormalClosure, "服务停止", CancellationToken.None).Wait();
                        item.Client.Dispose();
                    }
                    catch (Exception)
                    {
                    }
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
}