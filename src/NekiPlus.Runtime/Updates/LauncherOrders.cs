using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace NekiPlus.Runtime.Updates
{
    // Starts the launcher out of sight to do one thing.
    public sealed class LauncherOrders
    {
        private readonly string exePath;

        public LauncherOrders(string exePath)
        {
            this.exePath = exePath;
        }

        public UpdateRun Send(string order)
        {
            UpdateRun run = new UpdateRun();
            ThreadPool.QueueUserWorkItem(_ => run.End(Follow(order, run)));
            return run;
        }

        // Opens the new nekiplus, which waits until this neki has closed.
        public void Restart()
        {
            using Process game = Process.GetCurrentProcess();
            using Process? launcher = Process.Start(new ProcessStartInfo(
                exePath, LauncherLink.RestartAfter + " " + game.Id)
            {
                UseShellExecute = false,
            });
        }

        private bool Follow(string order, UpdateRun run)
        {
            try
            {
                using Process? work = Process.Start(
                    new ProcessStartInfo(exePath, order)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                    });
                while (work?.StandardOutput.ReadLine() is string line)
                {
                    run.Read(line);
                }
                work?.WaitForExit();
                return work?.ExitCode == 0;
            }
            catch (Exception problem) when (problem is Win32Exception
                || problem is IOException
                || problem is InvalidOperationException)
            {
                return false;
            }
        }
    }
}
