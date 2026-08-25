using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

using FFmpeg.AutoGen;

using ModelLibrary;

using static FFmpeg.AutoGen.ffmpeg;

namespace CommonLibrary.FFMpegs;

public unsafe class DynamicH264Encoder(int fps = 30, int bitrate = 5_000_000) : IDisposable
{
    private AVCodecContext* _codecContext;
    private AVFrame* _frame;
    private SwsContext* _swsContext;
    private int _currentWidth, _currentHeight;
    private readonly int _fps = fps;
    private readonly int _bitrate = bitrate;

    private Stopwatch watch = new();
    private bool disposedValue;

    public AVPixelFormat SrcFomart { get; private set; }

    private void Initialize(int width, int height)
    {
        // 释放旧资源
        if (_swsContext != null) { sws_freeContext(_swsContext); _swsContext = null; }
        if (_frame != null) { fixed (AVFrame** p = &_frame) av_frame_free(p); _frame = null; }
        if (_codecContext != null) { fixed (AVCodecContext** p = &_codecContext) avcodec_free_context(p); _codecContext = null; }

        _currentWidth = width;
        _currentHeight = height;

        AVCodec* codec = avcodec_find_encoder(AVCodecID.AV_CODEC_ID_H264);
        if (codec == null) throw new Exception("H.264编码器未找到");

        _codecContext = avcodec_alloc_context3(codec);
        _codecContext->width = width;
        _codecContext->height = height;
        _codecContext->time_base = new AVRational { num = 1, den = _fps };
        _codecContext->framerate = new AVRational { num = _fps, den = 1 };
        _codecContext->pix_fmt = AVPixelFormat.AV_PIX_FMT_YUV420P;
        _codecContext->bit_rate = _bitrate;
        _codecContext->gop_size = _fps;           // 改为 1 秒一个 IDR
        _codecContext->max_b_frames = 0;

        AVDictionary* opt = null;
        av_dict_set(&opt, "tune", "zerolatency", 0);
        av_dict_set(&opt, "preset", "ultrafast", 0);
        av_dict_set(&opt, "force_key_frames", "1", 0);
        av_dict_set(&opt, "x264-params", "sps-pps-idr=1", 0);

        int ret = avcodec_open2(_codecContext, codec, &opt);
        av_dict_free(&opt);
        if (ret < 0) throw new Exception($"avcodec_open2 失败: {ret}");

        _frame = av_frame_alloc();
        _frame->format = (int)AVPixelFormat.AV_PIX_FMT_YUV420P;
        _frame->width = width;
        _frame->height = height;
        ret = av_frame_get_buffer(_frame, 0);
        if (ret < 0) throw new Exception($"av_frame_get_buffer 失败: {ret}");

        _swsContext = sws_getContext(width, height, this.SrcFomart,
                                     width, height, AVPixelFormat.AV_PIX_FMT_YUV420P,
                                     1, null, null, null);
        if (_swsContext == null) throw new Exception("SWS上下文创建失败");
    }

    public byte[] Encode(CaptureFrame e)
    {
        if (e.FrameStep == 3)
        {
            this.SrcFomart = AVPixelFormat.AV_PIX_FMT_BGR24;
        }
        else if (e.FrameStep == 4)
        {
            this.SrcFomart = AVPixelFormat.AV_PIX_FMT_BGRA;
        }
        else throw new Exception("不支持的图像编码格式,只能24位BGR或32位RGBA");

        return this.Encode(e.FrameData, e.Size.Width, e.Size.Height, e.FrameStep);
    }

    public byte[] Encode(IntPtr bgrPtr, int width, int height, int bytesPerPixel = 3)
    {
        watch.Restart();
        //if (bgrData.Length != width * height * 3)
        //    throw new ArgumentException("BGR数据长度不正确");

        if (_codecContext == null || _currentWidth != width || _currentHeight != height)
            Initialize(width, height);

        var stride = width * bytesPerPixel;

        // 直接将指针传入 sws_scale，无需 fixed
        byte* srcPtr = (byte*)bgrPtr;
        byte*[] srcData = [srcPtr];
        int[] srcLinesize = [stride];

        av_frame_make_writable(_frame);
        byte*[] dstData = [_frame->data[0], _frame->data[1], _frame->data[2]];
        int[] dstLinesize = [_frame->linesize[0], _frame->linesize[1], _frame->linesize[2]];
        sws_scale(_swsContext, srcData, srcLinesize, 0, height, dstData, dstLinesize);
        return this.EncodeFrame();
    }

    private byte[] EncodeFrame()
    {
        int ret = avcodec_send_frame(_codecContext, _frame);
        if (ret < 0 && ret != AVERROR(EAGAIN))
            throw new Exception($"avcodec_send_frame 错误: {ret}");

        using var ms = new MemoryStream();
        AVPacket* packet = av_packet_alloc();
        while (true)
        {
            ret = avcodec_receive_packet(_codecContext, packet);
            if (ret == AVERROR(EAGAIN) || ret == AVERROR_EOF)
                break;
            if (ret < 0)
                throw new Exception($"avcodec_receive_packet 错误: {ret}");

            // 将 packet 数据复制到 MemoryStream
            byte[] data = new byte[packet->size];
            Marshal.Copy((IntPtr)packet->data, data, 0, packet->size);
            ms.Write(data, 0, data.Length);
            av_packet_unref(packet);
        }
        av_packet_free(&packet);

        byte[] merged = ms.ToArray();
        //Trace.WriteLine($"Encoded merged size: {merged.Length}");
        return merged;
    }

    public byte[] Encode(byte[] bgrData, int width, int height, int bytesPerPixel = 3)
    {
        watch.Restart();
        if (bytesPerPixel == 3)
        {
            this.SrcFomart = AVPixelFormat.AV_PIX_FMT_BGR24;
        }
        else if (bytesPerPixel == 4)
        {
            this.SrcFomart = AVPixelFormat.AV_PIX_FMT_BGRA;
        }
        else throw new Exception("不支持的图像编码格式,只能24位BGR或32位RGBA");

        if (_codecContext == null || _currentWidth != width || _currentHeight != height)
            Initialize(width, height);

        var stride = width * bytesPerPixel;
        fixed (byte* pBgr = bgrData)
        {
            byte*[] srcData = [pBgr];
            int[] srcLinesize = [stride];
            av_frame_make_writable(_frame);
            byte*[] dstData = [_frame->data[0], _frame->data[1], _frame->data[2]];
            int[] dstLinesize = [_frame->linesize[0], _frame->linesize[1], _frame->linesize[2]];
            sws_scale(_swsContext, srcData, srcLinesize, 0, height, dstData, dstLinesize);
        }

        return EncodeFrame();
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            if (disposing)
            {
                // TODO: 释放托管状态(托管对象)
                if (_swsContext != null)
                {
                    sws_freeContext(_swsContext);
                    _swsContext = null;
                }
                if (_frame != null)
                {
                    fixed (AVFrame** p = &_frame)
                        av_frame_free(p);
                    _frame = null;
                }
                if (_codecContext != null)
                {
                    fixed (AVCodecContext** p = &_codecContext)
                        avcodec_free_context(p);
                    _codecContext = null;
                }
            }

            // TODO: 释放未托管的资源(未托管的对象)并重写终结器
            // TODO: 将大型字段设置为 null
            disposedValue = true;
        }
    }

    // // TODO: 仅当“Dispose(bool disposing)”拥有用于释放未托管资源的代码时才替代终结器
    // ~DynamicH264Encoder()
    // {
    //     // 不要更改此代码。请将清理代码放入“Dispose(bool disposing)”方法中
    //     Dispose(disposing: false);
    // }

    public void Dispose()
    {
        // 不要更改此代码。请将清理代码放入“Dispose(bool disposing)”方法中
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

}
