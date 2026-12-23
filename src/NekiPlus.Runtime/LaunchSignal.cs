using System;
using System.IO;
using System.Threading;

namespace NekiPlus.Runtime
{
    // Tells a waiting nekiplus launcher that the game's main menu is open.
    public static class LaunchSignal
    {
        public static void Send(string name)
        {
            try
            {
                using (EventWaitHandle signal = new EventWaitHandle(false, EventResetMode.ManualReset, name))
                {
                    signal.Set();
                }
            }
            catch (Exception error) when (error is IOException
                || error is UnauthorizedAccessException
                || error is WaitHandleCannotBeOpenedException)
            {
                // The game must open even when the launcher cannot be told.
            }
        }
    }
}
