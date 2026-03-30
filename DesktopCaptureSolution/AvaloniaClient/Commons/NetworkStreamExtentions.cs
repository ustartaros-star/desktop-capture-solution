using System;
using System.Net.Sockets;

namespace AvaloniaClient.Commons;

public static class NetworkStreamExtentions
{
    public static byte[] ReadBytes(this NetworkStream stream, int dataLength, int timeOutMillSeconds = 0)
    {
        byte[] array = new byte[dataLength];
        int num = 0;
        int num2 = 0;
        DateTime now = DateTime.Now;
        do
        {
            num2 = stream.Read(array, num, dataLength - num);
            if (num2 == 0)
            {
                break;
            }

            if (timeOutMillSeconds > 0)
            {
                DateTime now2 = DateTime.Now;
                if ((now2 - now).TotalMilliseconds >= (double)timeOutMillSeconds)
                {
                    throw new TimeoutException("等待服务端返回超时");
                }
            }

            num += num2;
        }
        while (num != dataLength);
        return array;
    }
}
