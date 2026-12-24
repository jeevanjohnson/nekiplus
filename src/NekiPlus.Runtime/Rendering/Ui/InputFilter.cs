using System;
using System.Windows.Forms;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Sees neki's window messages first and keeps the ones meant for the
    // overlay. Releases always go on, so neki never thinks a button that
    // was let go is still held.
    public sealed class InputFilter : IMessageFilter
    {
        private const int KeyDown = 0x0100;
        private const int Letter = 0x0102;
        private const int SystemKeyDown = 0x0104;
        private const int LeftDown = 0x0201;
        private const int LeftUp = 0x0202;
        private const int LeftDoubleClick = 0x0203;
        private const int RightDown = 0x0204;
        private const int MiddleDown = 0x0207;
        private const int Wheel = 0x020A;
        private const int SideDown = 0x020B;
        private const int WheelStep = 120;
        private const int ControlHeld = 0x0008;
        private const int HighBits = 16;

        private readonly Overlay overlay;

        public InputFilter(Overlay overlay)
        {
            this.overlay = overlay;
        }

        public bool PreFilterMessage(ref Message message)
        {
            switch (message.Msg)
            {
                case LeftDown:
                case LeftDoubleClick:
                    return overlay.MouseDown();
                case LeftUp:
                    overlay.MouseUp();
                    return false;
                case Wheel:
                    return overlay.Wheel(
                        High(message.WParam) / WheelStep,
                        (Low(message.WParam) & ControlHeld) != 0);
                case KeyDown:
                    return overlay.KeyDown((Keys)message.WParam.ToInt64());
                case RightDown:
                    return overlay.RightDown();
                case MiddleDown:
                case SideDown:
                case Letter:
                case SystemKeyDown:
                    return overlay.IsOpen;
                default:
                    return false;
            }
        }

        private static int Low(IntPtr value)
        {
            return (short)value.ToInt64();
        }

        private static int High(IntPtr value)
        {
            return (short)(value.ToInt64() >> HighBits);
        }
    }
}
