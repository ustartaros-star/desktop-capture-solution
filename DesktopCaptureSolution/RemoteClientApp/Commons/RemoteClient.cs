using System.Windows.Media;
using System.Windows.Media.Imaging;

using RemoteClientApp.Models;

using static RemoteClientApp.Models.Enums;

namespace RemoteClientApp.Commons;

internal class RemoteClient
{
    private readonly RemoteCaptureClient captureClient;
    private readonly RemoteControlClient controlClient;

    public event EventHandler<CaptureFrame> CaptureFrameEvent;
    public RemoteClient()
    {
        this.captureClient = new RemoteCaptureClient();
        this.captureClient.FrameEvent += this.CaptureClient_BitmapEvent;

        this.controlClient = new RemoteControlClient();
    }

    private void CaptureClient_BitmapEvent(object sender, byte[] buffer)
    {
        try
        {
            this.CaptureFrameEvent?.Invoke(this, new CaptureFrame() { FrameBuf = buffer, Size = this.captureClient.Size });
        }
        catch (Exception)
        {

            throw;
        }
        finally
        {

        }
    }

    public void Start(string host, int capturePort, int controlPort)
    {
        this.captureClient.Start(host, capturePort);
        this.controlClient.Start(host, controlPort);
    }

    internal void Stop()
    {
        this.captureClient.Close();
        this.controlClient.Close();
    }

    public void Mouse(MouseInfo info)
    {
        this.controlClient.SendInfo(info);
    }

    internal void Keyboard(Keys winFormsKey, int downOrUp)
    {
        this.controlClient.SendKey(winFormsKey, downOrUp);
    }
}
