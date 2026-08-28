namespace CommonLibrary.Commons
{
    public interface IMonitorControlService
    {
        void StartMonitorControl(int cameraPort);
        void StopMonitor();
    }
}