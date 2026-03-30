
using CommonLibrary.Commons;

Console.WriteLine("Hello, World!");
var monitor = new MonitorSerivce(null);
monitor.Start( ScreenManagerLibrary.Models.CaptureMode.DXGI, CommonLibrary.Models.DesktopMode.Tcp,11211,11212 );

Console.WriteLine("Server is running, press any key to exit...");
Console.ReadLine();
monitor.Stop();