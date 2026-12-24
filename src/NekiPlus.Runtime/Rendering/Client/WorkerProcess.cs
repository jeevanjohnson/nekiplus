using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class WorkerProcess : IHiddenProcess
    {
        private readonly Process process;
        private readonly ProcessGroup group;
        private readonly Action<string?> hear;
        private bool isSuspended;
        private Task sent = Task.CompletedTask;

        private WorkerProcess(WorkerFolder folder, string replay,
            bool isBackground, Action<string?> hear)
        {
            this.hear = hear;
            group = new ProcessGroup(isBackground);
            process = new Process
            {
                StartInfo = StartOf(folder, replay),
                EnableRaisingEvents = true,
            };
            process.OutputDataReceived += (_, line) => hear(line.Data);
        }

        public static IHiddenProcess Start(WorkerFolder folder,
            string replay, bool isBackground, Action<string?> hear)
        {
            WorkerProcess worker = new WorkerProcess(
                folder, replay, isBackground, hear);
            try
            {
                worker.process.Start();
                worker.JoinGroup();
                worker.process.BeginOutputReadLine();
                return worker;
            }
            catch
            {
                // It may not be in the group yet.
                Try(worker.process.Kill);
                worker.Dispose();
                throw;
            }
        }

        // A program that stopped listening makes a write wait for ever, so
        // lines are written in the background, one after the other.
        public void Send(string line)
        {
            sent = sent.ContinueWith(
                _ => Write(line), TaskScheduler.Default);
        }

        public void SetBackground(bool isBackground)
        {
            group.SetBackground(isBackground);
        }

        public void Suspend(bool suspended)
        {
            if (isSuspended != suspended)
            {
                isSuspended = suspended;
                Try(() => ProcessGroup.Suspend(process, suspended));
            }
        }

        public void Dispose()
        {
            const int patienceMs = 3000;
            group.Dispose();
            Try(() => process.WaitForExit(patienceMs));
            process.Dispose();
        }

        // Windows takes no program that has already ended. Its closed output
        // tells that better than the error does.
        private void JoinGroup()
        {
            const int patienceMs = 1000;
            try
            {
                group.Add(process);
            }
            catch (Win32Exception) when (process.WaitForExit(patienceMs))
            {
            }
        }

        private void Write(string line)
        {
            try
            {
                process.StandardInput.WriteLine(line);
                process.StandardInput.Flush();
            }
            catch (Exception problem) when (problem is IOException
                || problem is InvalidOperationException)
            {
                hear(null);
            }
        }

        private static ProcessStartInfo StartOf(
            WorkerFolder folder, string replay)
        {
            ProcessStartInfo start = new ProcessStartInfo(
                folder.Executable, "\"" + replay + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                WorkingDirectory =
                    Path.GetDirectoryName(folder.Executable)!,
            };
            start.EnvironmentVariables[RenderMode.JobVariable] =
                folder.Job.Path;
            return start;
        }

        private static void Try(Action action)
        {
            try
            {
                action();
            }
            catch (InvalidOperationException)
            {
            }
            catch (Win32Exception)
            {
            }
        }
    }
}
