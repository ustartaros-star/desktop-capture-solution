using CommonLibrary.Models;

namespace CommonLibrary.Commons
{
    public static class ControlManager
    {
        private static readonly Queue<ControlPackage> controlPackages = new();
        private static Thread loopThread;
        private static CancellationTokenSource cts;
        public static void Start()
        {
            cts = new CancellationTokenSource();
            loopThread = new Thread(LoopExecutePackageMethod) { IsBackground = true };
            loopThread.Start();
        }

        private static void LoopExecutePackageMethod()
        {
            while (!cts.IsCancellationRequested)
            {
                try
                {
                    if (controlPackages.TryDequeue(out var pack))
                    {
                        if (pack == null) continue;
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
                }
                catch (Exception)
                {

                }
            }
        }

        internal static void Add(ControlPackage controlPackage)
        {
            if (controlPackage == null)
                return;
            controlPackages.Enqueue(controlPackage);
        }

        public static void Stop()
        {
            cts?.Cancel();
            loopThread?.Join(1000);
            controlPackages.Clear();
        }
    }
}
