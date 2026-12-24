using System;
using System.Collections.Generic;
using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Remote
{
    public sealed class RemoteMouse
    {
        private const uint WheelMessage = 0x020A;
        private const int WheelStep = 120;
        private const int HighBits = 16;
        private const int LowMask = 0xFFFF;

        private static readonly Dictionary<string, Button> Buttons =
            new Dictionary<string, Button>
            {
                ["left"] = new Button(0x0201, 0x0202, 0x0001),
                ["right"] = new Button(0x0204, 0x0205, 0x0002),
                ["middle"] = new Button(0x0207, 0x0208, 0x0010),
            };

        private readonly RemoteWindow window;
        private Point place;

        public RemoteMouse(RemoteWindow window)
        {
            this.window = window;
            Move(Point.Empty);
        }

        public static Point ScreenPlace { get; private set; }

        public void Move(Point wanted)
        {
            if (!new Rectangle(Point.Empty, window.Size).Contains(wanted))
            {
                throw new FormatException(
                    "that place is outside the picture");
            }
            place = wanted;
            ScreenPlace = window.OnScreen(wanted);
        }

        public void Press(string name)
        {
            Button button = Find(name);
            window.Send(button.Down, button.Held, Pack(place));
        }

        public void Release(string name)
        {
            window.Send(Find(name).Up, 0, Pack(place));
        }

        public void Turn(int steps)
        {
            int amount = (steps * WheelStep) << HighBits;
            window.Send(WheelMessage, amount, Pack(ScreenPlace));
        }

        private static Button Find(string name)
        {
            return Buttons.TryGetValue(name, out Button? button)
                ? button
                : throw new FormatException($"no mouse button '{name}'");
        }

        private static int Pack(Point point)
        {
            return (point.Y << HighBits) | (point.X & LowMask);
        }

        private sealed class Button
        {
            public Button(uint down, uint up, int held)
            {
                Down = down;
                Up = up;
                Held = held;
            }

            public uint Down { get; }

            public uint Up { get; }

            public int Held { get; }
        }
    }
}
