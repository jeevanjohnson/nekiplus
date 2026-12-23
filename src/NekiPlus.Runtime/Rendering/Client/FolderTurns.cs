using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NekiPlus.Runtime.Rendering.Client
{
    // Two hidden nekis must never use the same folder at once.
    internal static class FolderTurns
    {
        private static readonly Dictionary<string, Task> LastTurns =
            new Dictionary<string, Task>(
                StringComparer.OrdinalIgnoreCase);

        // Returns when the turn before this one is over.
        public static Task Take(string folder, Task turn)
        {
            lock (LastTurns)
            {
                Task before = Last(folder);
                LastTurns[folder] = turn;
                return before;
            }
        }

        public static bool WaitUntilFree(string folder, TimeSpan longest)
        {
            Task last;
            lock (LastTurns)
            {
                last = Last(folder);
            }
            return last.Wait(longest);
        }

        private static Task Last(string folder)
        {
            return LastTurns.TryGetValue(folder, out Task? last)
                ? last : Task.CompletedTask;
        }
    }
}
