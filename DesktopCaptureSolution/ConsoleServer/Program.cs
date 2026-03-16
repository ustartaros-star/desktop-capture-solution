using ConsoleServer.Commons;

Console.WriteLine("Hello, World!");
var monitor = new CameraService();
monitor.StartMonitorCamera(11211);

Console.WriteLine("Server is running, press any key to exit...");
Console.ReadLine();
monitor.StopMonitorCamera();