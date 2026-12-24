using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace NekiPlus.Runtime.Rendering.Remote
{
    public sealed class RemoteWindow
    {
        private const uint CloseMessage = 0x0010;

        private readonly IntPtr handle;

        public RemoteWindow(GameMembers members)
        {
            object window = members.Method("gameWindow").Invoke(null, null)!;
            handle = (IntPtr)window.GetType()
                .GetProperty("Handle")!.GetValue(window)!;
        }

        public Size Size
        {
            get
            {
                GetClientRect(handle, out Edges edges);
                return new Size(edges.Right, edges.Bottom);
            }
        }

        public Point OnScreen(Point place)
        {
            ClientToScreen(handle, ref place);
            return place;
        }

        public void Send(uint message, int value, int details)
        {
            Post(handle, message, value, details);
        }

        // Letters go to the text field that is being typed in, if any.
        public void SendKey(uint message, int key, int details)
        {
            IntPtr typedIn = GetFocus();
            Post(typedIn == IntPtr.Zero ? handle : typedIn,
                message, key, details);
        }

        public void AskToClose()
        {
            Send(CloseMessage, 0, 0);
        }

        private static void Post(
            IntPtr target, uint message, int value, int details)
        {
            if (!PostMessage(target, message,
                new IntPtr(value), new IntPtr(details)))
            {
                throw new InvalidOperationException(
                    "neki's window took no message");
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Edges
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(
            IntPtr window, out Edges edges);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(
            IntPtr window, ref Point place);

        [DllImport("user32.dll")]
        private static extern IntPtr GetFocus();

        [DllImport("user32.dll", EntryPoint = "PostMessageW")]
        private static extern bool PostMessage(
            IntPtr window, uint message, IntPtr value, IntPtr details);
    }
}
