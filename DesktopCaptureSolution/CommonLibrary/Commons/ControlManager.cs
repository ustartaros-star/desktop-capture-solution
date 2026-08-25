using CommonLibrary.Models;
using System.Threading.Channels;

namespace CommonLibrary.Commons
{
    public static class ControlManager
    {
        private static readonly Channel<ControlPackage> controlPackages = Channel.CreateUnbounded<ControlPackage>();
        private static Thread loopThread;
        private static CancellationTokenSource cts;
        public static void Start()
        {
            cts = new CancellationTokenSource();
            //loopThread = new Thread(LoopExecutePackageMethod) { IsBackground = true };
            //loopThread.Start();

            Task.Run(LoopExecutePackageMethod);
        }

        private static async void LoopExecutePackageMethod()
        {
            //TODO：一定要管理员权限启动，否则当有任务管理器出现时，所有的动作将不会响应，这是windows安全限制
            try
            {
                await foreach (var pack in controlPackages.Reader.ReadAllAsync(cts.Token))
                {
                    try
                    {
                        //有包就执行
                        switch (pack.ControlMode)
                        {
                            case ControlMode.Mouse:
                                MouseHelper.MouseEvent(pack.MouseInfo);
                                break;
                            case ControlMode.Keyboard:
                                KeyboardHelper.Key(pack.KeyInfo);
                                break;
                        }
                    }
                    catch (Exception)
                    {

                    }
                }
            }
            catch (Exception)
            {
            }
        }

        internal static void Add(ControlPackage controlPackage)
        {
            if (controlPackage == null)
                return;
           // controlPackages.Enqueue(controlPackage);
           controlPackages.Writer.TryWrite(controlPackage);
        }

        public static void Stop()
        {
            cts?.Cancel();
            //loopThread?.Join(1000);
            //controlPackages.Clear();
        }
    }
}
