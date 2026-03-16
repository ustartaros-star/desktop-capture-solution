using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace CommonLibrary.Commons;

internal static class CommonExtensions
{
    public static ImageCodecInfo GetEncoderInfo(this string mimeType)
    {
        ImageCodecInfo[] imageEncoders = ImageCodecInfo.GetImageEncoders();
        for (int i = 0; i < imageEncoders.Length; i++)
        {
            if (imageEncoders[i].MimeType == mimeType)
            {
                return imageEncoders[i];
            }
        }

        return null;
    }

    public static byte[] CompressBitmapToPngAndDeflate(this Bitmap bitmap, ImageCodecInfo encodec, EncoderParameters encoderParameters)
    {
        using MemoryStream memoryStream = new MemoryStream();
        bitmap.Save(memoryStream, encodec, encoderParameters);
        return memoryStream.ToArray();
    }

    [DllImport("kernel32.dll")]
    public static extern UIntPtr SetThreadAffinityMask(IntPtr hThread, UIntPtr dwThreadAffinityMask);

    [DllImport("kernel32.dll")]
    public static extern IntPtr GetCurrentThread();

    public static ulong SetCpuID(this int id)
    {
        long num = 0L;
        if (id < 0 || id >= Environment.ProcessorCount)
        {
            id = 0;
        }

        return (ulong)(num | (1L << id));
    }

}
