using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;

using ModelLibrary;

using SharpDX.Direct3D11;
using SharpDX.DXGI;

using Windows.Graphics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;

using Device = SharpDX.Direct3D11.Device;
using MapFlags = SharpDX.Direct3D11.MapFlags;
using Size = System.Drawing.Size;

namespace WGCCaptureLibrary
{
    /// <summary>
    /// Windows Graphics Capture类（屏幕、窗口截图）
    /// </summary>
    public class WgcCapture : IDesktopCapture
    {
        public WgcCapture(CaptureType captureType)
        {
            if (!GraphicsCaptureSession.IsSupported())
            {
                throw new Exception("不支Windows Graphics Capture API");
            }

            var hWnd = MonitorUtils.GetMonitors().First().MonitorHandle;
            var item = captureType == CaptureType.Screen ? CaptureUtils.CreateItemForMonitor(hWnd) : CaptureUtils.CreateItemForWindow(hWnd);
            CaptureSize = new Size(item.Size.Width, item.Size.Height);

            var d3dDevice = Direct3D11Utils.CreateDevice(false);
            _device = Direct3D11Utils.CreateSharpDxDevice(d3dDevice);
            _framePool = Direct3D11CaptureFramePool.CreateFreeThreaded(d3dDevice, pixelFormat: DirectXPixelFormat.B8G8R8A8UIntNormalized, numberOfBuffers: 1, item.Size);
            _desktopImageTexture = CreateTexture2D(_device, item.Size);
            _framePool.FrameArrived += OnFrameArrived;
            item.Closed += (i, _) =>
            {
                _framePool.FrameArrived -= OnFrameArrived;
                StopCapture();
                ItemClosed?.Invoke(this, i);
            };
            _session = _framePool.CreateCaptureSession(item);
        }

        private Texture2D CreateTexture2D(Device device, SizeInt32 size)
        {
            return new Texture2D(device, new Texture2DDescription
            {
                CpuAccessFlags = CpuAccessFlags.Read,
                BindFlags = BindFlags.None,
                Format = Format.B8G8R8A8_UNorm,
                Width = size.Width,
                Height = size.Height,
                OptionFlags = ResourceOptionFlags.None,
                MipLevels = 1,
                ArraySize = 1,
                SampleDescription = { Count = 1, Quality = 0 },
                Usage = ResourceUsage.Staging
            });
        }

        /// <summary>
        /// 开始捕获
        /// </summary>
        public void StartCapture()
        {
            _session.StartCapture();
        }

        /// <summary>
        /// 停止捕获
        /// </summary>
        public void StopCapture()
        {
            Dispose();
        }

        private void OnFrameArrived(Direct3D11CaptureFramePool sender, object args)
        {
            try
            {
                using var frame = _framePool.TryGetNextFrame();
                if (frame == null) return;
                var captureFrame = CopyFrameToBytes(frame);
                if (captureFrame != null)
                    FrameArrived?.Invoke(this, captureFrame);
            }
            catch (Exception)
            {
                // ignored
            }
        }

        private CaptureFrame CopyFrameToBytes(Direct3D11CaptureFrame frame)
        {

            try
            {
                using var bitmap = Direct3D11Utils.CreateSharpDxTexture2D(frame.Surface);
                _device.ImmediateContext.CopyResource(bitmap, _desktopImageTexture);
                // 将Texture2D资源映射到CPU内存
                var mappedResource = _device.ImmediateContext.MapSubresource(_desktopImageTexture, 0, MapMode.Read, MapFlags.None);
                //Bgra32
                var bytesPerPixel = 4;
                var width = _desktopImageTexture.Description.Width;
                var height = _desktopImageTexture.Description.Height;


                var size = new System.Drawing.Size(width, height);
                if (CaptureSize.Width != width || CaptureSize.Height != height)
                {
                    size = new Size(CaptureSize.Width, CaptureSize.Height);
                }

                this.CurrentSize = size;
                var length = size.Width * size.Height * bytesPerPixel;

                var dataPtr = Marshal.AllocHGlobal(length);
                Win32API.CopyMemory(dataPtr, mappedResource.DataPointer, length);
                _device.ImmediateContext.UnmapSubresource(_desktopImageTexture, 0);
                return new CaptureFrame() { Size = size, FrameData = dataPtr };
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// 释放
        /// </summary>
        public void Dispose()
        {
            _session?.Dispose();
            _framePool?.Dispose();
            _desktopImageTexture?.Dispose();
            _device?.Dispose();
        }

        /// <summary>
        ///  捕获图像大小,默认为捕获源大小
        /// </summary>
        public Size CaptureSize { get; set; }
        public Size CurrentSize { get; set; }

        /// <summary>
        /// 新帧到达事件
        /// </summary>
        public event EventHandler<CaptureFrame> FrameArrived;

        /// <summary>
        /// 捕获项关闭事件
        /// </summary>
        public event EventHandler<GraphicsCaptureItem> ItemClosed;

        #region 私有字段

        private readonly Device _device;
        private Direct3D11CaptureFramePool _framePool;
        private GraphicsCaptureSession _session;
        private readonly Texture2D _desktopImageTexture;

        #endregion
    }
}