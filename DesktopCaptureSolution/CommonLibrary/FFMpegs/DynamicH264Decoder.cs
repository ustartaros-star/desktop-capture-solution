
using System.Diagnostics;
using System.Runtime.InteropServices;

using FFmpeg.AutoGen;

using static FFmpeg.AutoGen.ffmpeg;
using static GeneralTool.CoreLibrary.AuboSixAxisMechanicalArm.MetaData;

namespace CommonLibrary.FFMpegs;

public unsafe class DynamicH264Decoder : IDisposable
{
    private AVCodecContext* _codecContext;
    private AVFrame* _frame;
    private SwsContext* _swsContext;
    private int _currentWidth, _currentHeight;

    private Stopwatch watch = new();
    private bool disposedValue;

    public AVPixelFormat DstFormat { get; private set; }

    private void Initialize(int width, int height)
    {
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

        _currentWidth = width;
        _currentHeight = height;

        AVCodec* codec = avcodec_find_decoder(AVCodecID.AV_CODEC_ID_H264);
        if (codec == null) throw new Exception("H.264解码器未找到");

        _codecContext = avcodec_alloc_context3(codec);
        _codecContext->pix_fmt = AVPixelFormat.AV_PIX_FMT_YUV420P;
        _codecContext->flags |= AV_CODEC_FLAG_LOW_DELAY;
        int ret = avcodec_open2(_codecContext, codec, null);
        if (ret < 0) throw new Exception($"avcodec_open2 解码器失败: {ret}");

        _frame = av_frame_alloc();

        _swsContext = sws_getContext(width, height, AVPixelFormat.AV_PIX_FMT_YUV420P,
                                     width, height, this.DstFormat,
                                     1, null, null, null);
        if (_swsContext == null) throw new Exception("SWS上下文创建失败");
    }

    private bool _waitingForKeyFrame = true; // 新增：初始化后等待关键帧

    public byte[] Decode(ReadOnlySpan<byte> h264Data, int width, int height, int step = 3)
    {
        watch.Restart();

        if (step == 3) this.DstFormat = AVPixelFormat.AV_PIX_FMT_BGR24;
        else if (step == 4) this.DstFormat = AVPixelFormat.AV_PIX_FMT_BGRA;
        else throw new ArgumentException("step must be 3 or 4");

        if (_codecContext == null || _currentWidth != width || _currentHeight != height)
        {
            Initialize(width, height);
            _waitingForKeyFrame = true;
        }

        // 发送数据
        AVPacket* packet = av_packet_alloc();
        int ret = av_new_packet(packet, h264Data.Length);
        if (ret < 0) { av_packet_free(&packet); throw new Exception($"av_new_packet 失败: {ret}"); }

        fixed (byte* pData = h264Data)
            Buffer.MemoryCopy(pData, packet->data, h264Data.Length, h264Data.Length);

        // 发送，处理 EAGAIN
        do
        {
            ret = avcodec_send_packet(_codecContext, packet);
            if (ret == AVERROR(EAGAIN))
            {
                var tmp = avcodec_receive_frame(_codecContext, _frame);
                if (tmp >= 0)
                    av_frame_unref(_frame);
            }
            //else if (ret < 0 && ret != AVERROR(EAGAIN))
            //{
            //    Trace.WriteLine($"发送错误: {ret}，重置解码器");
            //    avcodec_flush_buffers(_codecContext);
            //    // 清空所有输出
            //    while (avcodec_receive_frame(_codecContext, _frame) >= 0)
            //        av_frame_unref(_frame);
            //    _waitingForKeyFrame = true;
            //    av_packet_free(&packet);
            //    return null;
            //}
            else if (ret < 0 && ret != AVERROR(EAGAIN))
            {
                // 如果是无效数据，不重置解码器，只记录并丢弃该帧
                if (ret == AVERROR_INVALIDDATA)
                {
                    Trace.WriteLine($"无效数据帧，丢弃");
                    av_packet_free(&packet);
                    return null; // 不重置，等待后续帧
                }
                // 其他错误才重置
                Trace.WriteLine($"发送错误: {ret}，重置解码器");
                avcodec_flush_buffers(_codecContext);
                _waitingForKeyFrame = true;
                av_packet_free(&packet);
                return null;
            }
        } while (ret == AVERROR(EAGAIN));

        av_packet_free(&packet);

        if (ret < 0) throw new Exception($"avcodec_send_packet 错误: {ret}");

        // 接收帧
        ret = avcodec_receive_frame(_codecContext, _frame);
        if (ret == AVERROR(EAGAIN)) return null;
        if (ret < 0)
        {
            Trace.WriteLine($"解码错误: {ret}，重置解码器");
            avcodec_flush_buffers(_codecContext);
            while (avcodec_receive_frame(_codecContext, _frame) >= 0)
                av_frame_unref(_frame);
            _waitingForKeyFrame = true;
            return null;
        }

        bool isKeyFrame = (_frame->pict_type ==  AVPictureType.AV_PICTURE_TYPE_I);
        if (_waitingForKeyFrame && !isKeyFrame)
        {
            av_frame_unref(_frame);
            return null;
        }
        if (isKeyFrame)
            _waitingForKeyFrame = false;

        // 转换输出
        int stride = width * step;
        byte[] outputData = new byte[height * stride];
        fixed (byte* pOut = outputData)
        {
            byte*[] dstData = { pOut };
            int[] dstLinesize = { stride };
            byte*[] srcData = { _frame->data[0], _frame->data[1], _frame->data[2] };
            int[] srcLinesize = { _frame->linesize[0], _frame->linesize[1], _frame->linesize[2] };
            sws_scale(_swsContext, srcData, srcLinesize, 0, height, dstData, dstLinesize);
        }

        av_frame_unref(_frame);
        watch.Stop();
       // Trace.WriteLine($"Decode success, time: {watch.ElapsedMilliseconds}ms");
        return outputData;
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
    // ~DynamicH264Decoder()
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
