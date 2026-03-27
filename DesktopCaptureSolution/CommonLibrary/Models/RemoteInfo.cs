using System.Diagnostics;
using System.Net.Sockets;
using System.Net.WebSockets;

namespace CommonLibrary.Models
{
    public class RemoteInfo
    {
        public TcpClient Client { get; set; }

        public NetworkStream Stream { get; set; }

        public Stopwatch Stopwatch { get; set; } = new Stopwatch();

        public int CpuID { get; set; }

    }

    public class WebRemoteInfo
    {
        public WebSocket Client { get; set; }


        public Stopwatch Stopwatch { get; set; } = new Stopwatch();

        public int CpuID { get; set; }
        public string RemotePoint { get; internal set; }
    }
}
