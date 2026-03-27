using CommonLibrary.Models;

using GeneralTool.CoreLibrary.Interfaces;
using GeneralTool.CoreLibrary.Logs;

using ScreenManagerLibrary.Models;

namespace CommonLibrary.Commons;

/// <summary>
/// 监控服务总入口
/// </summary>
public class MonitorSerivce
{

    private IMonitorDesktopService desktopService;
    private readonly MonitorControlService controlService;
    public MonitorSerivce(ILog log)
    {
        log ??= new ConsoleLogInfo();

        this.controlService = new MonitorControlService(log);
    }

    public void Start(CaptureMode captureMode, DesktopMode desktopMode, int picturePort, int controlPort)
    {
        this.desktopService = desktopMode switch
        {
            DesktopMode.Tcp => new MonitorTcpDesktopService(),
            DesktopMode.WebRct => new MonitorWebDesktopService(),
            _ => throw new NotImplementedException(),
        };
        this.desktopService.StartMonitorCamera(picturePort, captureMode);
        this.controlService.StartMonitorControl(controlPort);
    }

    public void Stop()
    {
        this.desktopService?.StopMonitorCamera();
        this.controlService?.StopMonitor();
    }
}
