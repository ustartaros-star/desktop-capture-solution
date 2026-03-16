using GeneralTool.CoreLibrary.Interfaces;
using GeneralTool.CoreLibrary.Logs;

using ScreenManagerLibrary.Models;

namespace CommonLibrary.Commons;

/// <summary>
/// 监控服务总入口
/// </summary>
public class MoinitorSerivce
{
    private readonly ILog log;

    private MointorDesktopService desktopService;
    private MonitorControlService controlService;
    public MoinitorSerivce(ILog log)
    {
        log ??= new ConsoleLogInfo();
        this.log = log;
        this.desktopService = new MointorDesktopService(log);
        this.controlService = new MonitorControlService(log);
    }

    public void Start(CaptureMode captureMode, int picturePort, int controlPort)
    {
        this.desktopService.StartMonitorCamera(picturePort,captureMode);
        this.controlService.StartMonitorControl(controlPort);
    }

    public void Stop()
    {
        this.desktopService?.StopMonitorCamera();
        this.controlService?.StopMonitor();
    }
}
