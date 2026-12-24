using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Jobs;
using NekiPlus.Runtime.Rendering.Remote;

namespace NekiPlus.Runtime.Rendering
{
    public static class RenderMode
    {
        public const string JobVariable = "NEKIPLUS_RENDER_JOB";

        private static readonly string? JobPath =
            Environment.GetEnvironmentVariable(JobVariable);

        public static WorkerJob? Job { get; } =
            IsOn ? WorkerJob.Read(JobPath!) : null;

        public static bool IsOn => !string.IsNullOrEmpty(JobPath);

        // neki allows only one copy of itself. These run next to the player's.
        public static bool RunsBesidePlayer => IsOn || RemoteMode.IsOn;

        public static bool IsExport { get; } =
            Job?.Kind == JobKind.Export;

        public static void MarkFinished()
        {
            new JobFile(JobPath!).MarkFinished();
        }

        // neki leaves a play for good right after its last note. A preview
        // stays, so the player can watch the end and go back.
        public static bool StaysInPlay { get; } =
            Job?.Kind == JobKind.Preview;

        public static bool HidesKeys => Job?.ShowKeys == false;

        public static bool HidesScoreboard =>
            Job?.ShowScoreboard == false;

        public static bool HidesMods => Job?.ShowMods == false;

        // neki asks right before its first sound.
        public static int AudioDevice(int wanted)
        {
            const int noSound = 0;
            if (RemoteMode.IsOn)
            {
                Bass.SetOutput(noSound);
            }
            if (Job?.Kind == JobKind.Preview)
            {
                Bass.SetOutput(Job.OutputLevel);
            }
            return IsExport ? noSound : wanted;
        }

        public static bool RunsActionsInline(Action action)
        {
            if (!IsExport)
            {
                return false;
            }
            action();
            return true;
        }

        // Videos must not show where the player's real mouse is.
        public static Point MousePosition(Point real)
        {
            const int farAway = -20000;
            return IsOn ? new Point(farAway, farAway) : real;
        }

        public static bool WindowVisible(bool wanted)
        {
            return wanted && !IsOn;
        }
    }
}
