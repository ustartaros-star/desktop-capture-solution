using System.Diagnostics;
using System.Net.Sockets;

namespace CommonLibrary.Models;

public class RemoteInfo
{
    public TcpClient Client { get; set; }

    public NetworkStream Stream { get; set; }

    public Stopwatch Stopwatch { get; set; } = new Stopwatch();

    public int CpuID { get; set; }

}
