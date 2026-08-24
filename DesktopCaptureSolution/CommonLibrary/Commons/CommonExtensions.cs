using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

using CommonLibrary.FFMpegs;

using ModelLibrary;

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

    public static byte[] CompressBitmapToPngAndDeflate(CaptureFrame e, ImageCodecInfo encodec, EncoderParameters encoderParameters)
    {
        using var map = new Bitmap(e.Size.Width, e.Size.Height, e.Size.Width * e.FrameStep, System.Drawing.Imaging.PixelFormat.Format32bppRgb, e.FrameData);
        return CompressBitmapToPngAndDeflate(map, encodec, encoderParameters);
    }


    private static readonly DynamicH264Encoder h264encoder = new();
    public static byte[] CompressBitmapToPngAndDeflateByH264FFMpeg(CaptureFrame e)
    {
        return h264encoder.Encode(e);
    }
}
