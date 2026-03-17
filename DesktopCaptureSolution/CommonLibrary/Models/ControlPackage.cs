using System.Drawing;

using GeneralTool.CoreLibrary.Extensions;

namespace CommonLibrary.Models
{
    public enum ControlMode
    {
        Mouse,
        Keyboard
    }

    public enum MouseMode
    {
        LeftDown,
        MiddleDown,
        RightDown,
        Move,
        LeftUp,
        RightUp,
        MiddleUp,
        Wheel,
    }

    public record MouseInfo(MouseMode MouseMode, Point Point);

    public record KeyInfo(System.Windows.Forms.Keys Key, uint DownOrUp);

    public class ControlPackage
    {
        /// <summary>
        /// 控制类型
        /// </summary>
        public ControlMode ControlMode { get; set; }

        public MouseInfo MouseInfo { get; set; }

        public KeyInfo KeyInfo { get; set; }
        public ControlPackage(byte[] datas)
        {
            this.ControlMode = (ControlMode)datas[0];

            switch (this.ControlMode)
            {
                case ControlMode.Mouse:
                    var mouseMode = (MouseMode)datas[1];

                    var x = BitConverter.ToInt32(datas, 2);
                    var y = BitConverter.ToInt32(datas, 6);

                    var point = new Point(x, y);

                    this.MouseInfo = new MouseInfo(mouseMode, point);
                    break;
                case ControlMode.Keyboard:

                    var key = (Keys)BitConverter.ToInt32(datas,1);
                    this.KeyInfo = new KeyInfo(key, datas[5]);
                    break;
                default:
                    break;
            }
        }


    }
}
