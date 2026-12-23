using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Turns a pressed key into the letters it types on this keyboard. The
    // overlay keeps key presses from neki, so Windows' own letter messages
    // never arrive.
    public static class Typing
    {
        private const int KeyCount = 256;
        private const int Room = 8;
        private const uint LeaveKeyboardAlone = 0x4;

        public static string Letters(Keys key)
        {
            if (key == Keys.V && Control.ModifierKeys == Keys.Control)
            {
                return Pasted();
            }
            byte[] keys = new byte[KeyCount];
            GetKeyboardState(keys);
            StringBuilder letters = new StringBuilder(Room);
            int count = ToUnicode(
                (uint)key, 0, keys, letters, Room, LeaveKeyboardAlone);
            return count > 0
                ? letters.ToString().Substring(0, count) : string.Empty;
        }

        // Another program can hold the clipboard for a moment.
        private static string Pasted()
        {
            try
            {
                return Clipboard.GetText();
            }
            catch (ExternalException)
            {
                return string.Empty;
            }
        }

        [DllImport("user32.dll")]
        private static extern bool GetKeyboardState(byte[] keys);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ToUnicode(uint key, uint scanCode,
            byte[] keys, StringBuilder letters, int room, uint flags);
    }
}
