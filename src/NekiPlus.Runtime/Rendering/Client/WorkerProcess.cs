using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using NekiPlus.Runtime.Rendering.Audio;

namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class WorkerProcess : IDisposable
    {
        private const string NoReason = "The hidden neki closed too early.";

        private readonly Process process;
        private readonly ProcessGroup group;
        private bool isSuspended;
        private IReadOnlyList<int> sliderBreaks = new int[0];

        public WorkerProcess(
            WorkerFolder folder, string replay, bool isBackground)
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
                folder.JobPath;
            group = new ProcessGroup(isBackground);
            process = new Process
            {
                StartInfo = start,
                EnableRaisingEvents = true,
            };
            process.OutputDataReceived += (_, line) => Hear(line.Data);
            process.Start();
            group.Add(process);
            process.BeginOutputReadLine();
        }

        public double Share { get; private set; }

        public double FramesPerSecond { get; private set; }

        public ReplayMistakes? Mistakes { get; private set; }

        public double? Speed { get; private set; }

        public SoundReading? Sound { get; private set; }

        public bool IsDone { get; private set; }

        public string? Problem { get; private set; }

        public bool HasEnded => IsDone || Problem != null;

        public void Send(string command)
        {
            try
            {
                process.StandardInput.WriteLine(command);
                process.StandardInput.Flush();
            }
            catch (IOException)
            {
                Problem ??= NoReason;
            }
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

        private static void Try(Action action)
        {
            try
            {
                action();
            }
            catch (InvalidOperationException)
            {
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
        }

        private void Hear(string? line)
        {
            if (line == null)
            {
                Problem ??= IsDone ? null : NoReason;
                return;
            }
            string[] parts = line.Split(' ');
            switch (parts[0])
            {
                case WorkerReport.ProgressWord:
                    Share = Number(parts[1]);
                    FramesPerSecond = Number(parts[2]);
                    break;
                case WorkerReport.SliderBreaksWord:
                    sliderBreaks = Times(parts);
                    break;
                case WorkerReport.MissesWord:
                    Mistakes = new ReplayMistakes(
                        Times(parts), sliderBreaks);
                    break;
                case WorkerReport.SpeedWord:
                    Speed = Number(parts[1]);
                    break;
                case WorkerReport.SoundWord:
                    Sound = new SoundReading(
                        Number(parts[1]), Number(parts[2]),
                        Number(parts[3]), Number(parts[4]));
                    break;
                case WorkerReport.DoneWord:
                    IsDone = true;
                    break;
                case WorkerReport.FailedWord:
                    Problem = line.Substring(
                        WorkerReport.FailedWord.Length).Trim();
                    break;
            }
        }

        private static List<int> Times(IEnumerable<string> parts)
        {
            return parts.Skip(1)
                .Where(part => part.Length > 0)
                .Select(part => (int)Number(part)).ToList();
        }

        private static double Number(string text)
        {
            return double.Parse(text, CultureInfo.InvariantCulture);
        }
    }
}
