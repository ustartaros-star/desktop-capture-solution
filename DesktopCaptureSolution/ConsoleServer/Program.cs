
using CommonLibrary.Commons;

Console.WriteLine("Hello, World!");
var monitor = new MointorService();
monitor.StartMonitorCamera(11211);

Console.WriteLine("Server is running, press any key to exit...");
Console.ReadLine();
monitor.StopMonitorCamera();