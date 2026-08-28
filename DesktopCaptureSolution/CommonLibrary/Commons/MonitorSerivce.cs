using CommonLibrary.FFMpegs;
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
    private IMonitorControlService controlService;
    private readonly ILog log;
    public MonitorSerivce(ILog log)
    {

        log ??= new ConsoleLogInfo();
        this.log = log;
    }

    public void Start(CaptureMode captureMode, DesktopMode desktopMode, int picturePort, int controlPort, string ffmpegPath = null)
    {
        if (!string.IsNullOrWhiteSpace(ffmpegPath))
        {
            StaticPropertys.RootPath = ffmpegPath;
            StaticPropertys.IsFFMpeg = true;
        }
        else
        {
            StaticPropertys.IsFFMpeg = false;
        }
        this.desktopService = desktopMode switch
        {
            DesktopMode.Tcp => new MonitorTcpDesktopService(this.log),
            DesktopMode.WebRct => new MonitorWebDesktopService(this.log),
            _ => throw new NotImplementedException(),
        };

        this.controlService = desktopMode switch
        {
            DesktopMode.Tcp => new MonitorTcpControlService(this.log),
            DesktopMode.WebRct => new MonitorWebControlService(this.log),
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
