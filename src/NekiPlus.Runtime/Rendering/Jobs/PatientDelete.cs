using System;
using System.IO;
using System.Threading;

namespace NekiPlus.Runtime.Rendering.Jobs
{
    // A program that was just ended can hold its files a little longer.
    public static class PatientDelete
    {
        private const int Tries = 20;
        private const int WaitMs = 100;

        // Returns whether the file is gone.
        public static bool Try(string path)
        {
            for (int left = Tries; left > 0 && File.Exists(path); left--)
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception problem) when (problem is IOException
                    || problem is UnauthorizedAccessException)
                {
                    Thread.Sleep(WaitMs);
                }
            }
            return !File.Exists(path);
        }
    }
}
