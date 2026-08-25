using System.Net;
using System.Net.Sockets;

using CommonLibrary.FFMpegs;

using GeneralTool.CoreLibrary.SocketLib;

namespace RemoteClientApp.Commons;

public class RemoteCaptureClient
{
    private TcpClient client;
    private NetworkStream stream;
    public double RecFps { get; private set; }
    private DateTime rec_start_time;
    private int rec_frame_count;

    public double ShowFps { get; private set; }
    public Size Size { get; private set; }

    private DateTime show_start_time;
    private int show_frame_count;
    private byte[] buffer;
    public event EventHandler<byte[]> FrameEvent;
    private CancellationTokenSource cts;
    private Thread showImgThread;
    private Thread loadImgThread;
    public event EventHandler LostConnectedEvent;

    public async void Start(string ip, int port)
    {
        this.Close();
        this.cts = new CancellationTokenSource();
        //先开启图像服务
        this.client = new TcpClient();
        // 将域名解析为 IP 地址
        var ipAdd = GetIPAddress(ip);

        await client.ConnectAsync(ipAdd, port);
        this.stream = this.client.GetStream();

        if (!StaticPropertys.IsFFMpeg)
        {
            //获取尺寸
            this.showImgThread = new Thread(this.ShowImageMethod) { IsBackground = true };
            this.showImgThread.Start();

            this.loadImgThread = new Thread(this.LoadImageAsync) { IsBackground = true };
            this.loadImgThread.Start();
        }
        else
        {
            this.loadImgThread = new Thread(this.LoadImageH264Async) { IsBackground = true };
            this.loadImgThread.Start();
        }
       
    }

    private void LoadImageH264Async()
    {
        this.rec_start_time = DateTime.Now;
        while (!this.cts.IsCancellationRequested)
        {

            // 处理接收到的数据，这里简单保存为文件
            try
            {
                // 接收数据长度（假设长度用 4 字节的整数表示）
                byte[] lengthBuffer = this.stream.ReadBytes(4);

                if (lengthBuffer.Length != 4)
                {
                    Console.WriteLine("接收数据长度时出错。");
                    stream.Close();
                    client.Close();
                    return;
                }
                int dataLength = BitConverter.ToInt32(lengthBuffer, 0);

                if (dataLength == 0)
                {
                    break;
                }
                var dataBuffer = this.stream.ReadBytes(dataLength);
                this.FrameEvent?.Invoke(this, dataBuffer);
                //更新帧率
                this.UpdateRecFrame();
              
            }
            catch
            {
                break;
            }
        }

        this.LostConnectedEvent?.Invoke(this, EventArgs.Empty);
        this.cts?.Cancel();
    }

    private static IPAddress GetIPAddress(string text)
    {
        var addresses = Dns.GetHostAddresses(text);
        foreach (var address in addresses)
        {
            if (address.ToString().Equals(text))
                return address;
        }
        return addresses.FirstOrDefault();
    }


    private void ShowImageMethod()
    {
        this.show_start_time = DateTime.Now;
        while (!this.cts.IsCancellationRequested)
        {
            if (this.buffer == null)
            {
                Thread.Sleep(1);
                continue;
            }

            try
            {

                //var time = DateTime.Now;
                ////var currentBuf = this.DecompressDeflateAndLoadPng(this.buffer);
                //var ct = DateTime.Now;
                //Trace.WriteLine((ct - time).TotalMilliseconds);
                this.FrameEvent?.Invoke(this, this.buffer);

            }
            catch (Exception)
            {
                break;
            }
            finally
            {
                this.UpdateShowFrame();
            }

            this.buffer = null;
        }


    }

    private void LoadImageAsync()
    {
        this.rec_start_time = DateTime.Now;
        while (!this.cts.IsCancellationRequested)
        {

            // 处理接收到的数据，这里简单保存为文件
            try
            {
                // 接收数据长度（假设长度用 4 字节的整数表示）
                byte[] lengthBuffer = this.stream.ReadBytes(4);

                if (lengthBuffer.Length != 4)
                {
                    Console.WriteLine("接收数据长度时出错。");
                    stream.Close();
                    client.Close();
                    return;
                }
                int dataLength = BitConverter.ToInt32(lengthBuffer, 0);

                if (dataLength == 0)
                {
                    break;
                }
                var dataBuffer = this.stream.ReadBytes(dataLength);

                //更新帧率
                this.UpdateRecFrame();
                if (this.buffer != null)
                    continue;

                this.buffer = dataBuffer;
            }
            catch
            {
                break;
            }
        }

        this.LostConnectedEvent?.Invoke(this, EventArgs.Empty);
        this.cts?.Cancel();
    }


    private void UpdateRecFrame()
    {
        this.rec_frame_count++;
        TimeSpan elapsed_time = DateTime.Now - this.rec_start_time;
        if (elapsed_time.TotalSeconds > 0)
        {
            this.RecFps = this.rec_frame_count / elapsed_time.TotalSeconds;
        }
        if (elapsed_time.TotalSeconds > 1)
        {
            this.rec_frame_count = 0;
            this.rec_start_time = DateTime.Now;
        }
    }

    private void UpdateShowFrame()
    {
        this.show_frame_count++;
        TimeSpan elapsed_time = DateTime.Now - this.show_start_time;
        if (elapsed_time.TotalSeconds > 0)
        {
            this.ShowFps = this.show_frame_count / elapsed_time.TotalSeconds;
        }
        if (elapsed_time.TotalSeconds > 1)
        {
            this.show_frame_count = 0;
            this.show_start_time = DateTime.Now;
        }
    }

    internal void Close()
    {
        try
        {
            this.cts?.Cancel();
            this.client?.Close();
            this.client?.Dispose();
        }
        catch (Exception)
        {

        }

        this.loadImgThread?.Join(1000);
        this.showImgThread?.Join(1000);
    }
}
