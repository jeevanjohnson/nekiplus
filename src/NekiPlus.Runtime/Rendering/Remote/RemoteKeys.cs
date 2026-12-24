using System;
using System.Runtime.InteropServices;

namespace NekiPlus.Runtime.Rendering.Remote
{
    // Windows keeps one set of held keys per program. Changing neki's own set
    // is enough for all code that asks, and no other program notices.
    public sealed class RemoteKeys
    {
        private const uint DownMessage = 0x0100;
        private const uint UpMessage = 0x0101;
        private const int KeyCount = 256;
        private const byte Held = 0x80;
        private const int ScanPlace = 16;
        private const int FirstPress = 1;
        private const int LetGo = unchecked((int)0xC0000001);

        private readonly RemoteWindow window;

        public RemoteKeys(RemoteWindow window)
        {
            this.window = window;
        }

        public void Press(int key)
        {
            Hold(key, Held);
            window.SendKey(DownMessage, key, Scan(key) | FirstPress);
        }

        public void Release(int key)
        {
            Hold(key, 0);
            window.SendKey(UpMessage, key, Scan(key) | LetGo);
        }

        private static void Hold(int key, byte state)
        {
            if (key <= 0 || key >= KeyCount)
            {
                throw new FormatException($"no key {key}");
            }
            byte[] keys = new byte[KeyCount];
            GetKeyboardState(keys);
            keys[key] = state;
            SetKeyboardState(keys);
        }

        private static int Scan(int key)
        {
            return (int)MapVirtualKey((uint)key, 0) << ScanPlace;
        }

        [DllImport("user32.dll")]
        private static extern bool GetKeyboardState(byte[] keys);

        [DllImport("user32.dll")]
        private static extern bool SetKeyboardState(byte[] keys);

        [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
        private static extern uint MapVirtualKey(uint key, uint kind);
    }
}
