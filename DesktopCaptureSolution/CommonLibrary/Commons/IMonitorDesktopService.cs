using ScreenManagerLibrary.Models;

namespace CommonLibrary.Commons
{
    public interface IMonitorDesktopService
    {
        bool Inited { get; }

        void StartMonitorCamera(int cameraPort, CaptureMode mode = CaptureMode.Auto);
        void StopMonitorCamera();
    }
}