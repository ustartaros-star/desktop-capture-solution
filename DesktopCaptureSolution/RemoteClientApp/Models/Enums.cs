using System.Drawing;

namespace RemoteClientApp.Models
{
    public class Enums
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

        public class MouseInfo(MouseMode mouseMode, Point point)
        {
            public MouseMode MouseMode { get; set; } = mouseMode;
            public Point Point { get; set; } = point;
        }
    }
}
