using System.Net;
using System.Net.Sockets;

using static RemoteClientApp.Models.Enums;

namespace RemoteClientApp.Commons
{
    public class RemoteControlClient
    {
        private TcpClient client;
        private NetworkStream stream;

        public async void Start(string ip, int port)
        {
            try
            {
                //先开启图像服务
                this.client = new TcpClient();
                // 将域名解析为 IP 地址
                var ipAdd = this.GetIPAddress(ip);

                await client.ConnectAsync(ipAdd, port);
                this.stream = this.client.GetStream();

            }
            catch (Exception ex)
            {
                throw new Exception($"连接远程图像服务出现异常:{ex.Message}");
            }

        }


        public void SendInfo(MouseInfo info)
        {
            var x = info.Point.X;
            var y = info.Point.Y;

            var controlBuf = (byte)ControlMode.Mouse;
            var mouseBuf = (byte)info.MouseMode;
            var xBuf = BitConverter.GetBytes(x);
            var yBuf = BitConverter.GetBytes(y);

            var buff = new List<byte>();
            buff.AddRange(controlBuf);
            buff.AddRange(mouseBuf);
            buff.AddRange(xBuf);
            buff.AddRange(yBuf);

            var lenBuf = BitConverter.GetBytes(buff.Count);
            try
            {
                this.stream.Write(lenBuf);
                this.stream.Write(buff.ToArray());
                this.stream.Flush();
            }
            catch (Exception)
            {
            }
        }

        internal void SendKey(Keys winFormsKey, int downOrUp)
        {
            var controlBuf = (byte)ControlMode.Keyboard;
            var keyBuf = BitConverter.GetBytes((int)winFormsKey);
            var buf = new byte[6];
            buf[1] = controlBuf;
           
            Array.Copy(keyBuf,0,buf,1,keyBuf.Length);
            buf[5] = (byte)downOrUp;
            var lenBuf = BitConverter.GetBytes(buf.Length);
            try
            {
                this.stream.Write(lenBuf);
                this.stream.Write(buf);
                this.stream.Flush();
            }
            catch (Exception)
            {
            }
        }

        private IPAddress GetIPAddress(string text)
        {
            var addresses = Dns.GetHostAddresses(text);
            foreach (var address in addresses)
            {
                if (address.ToString().Equals(text))
                    return address;
            }
            return addresses.FirstOrDefault();
        }




        internal void Close()
        {
            try
            {
                this.client?.Close();
                this.client?.Dispose();
            }
            catch (Exception)
            {

            }
        }

      
    }
}
