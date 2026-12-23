using System.Globalization;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public static class TaskWords
    {
        private const string Nothing = "–";
        private const double FullPercent = 100.0;

        public static string Heading(RenderTask task)
        {
            switch (task.State)
            {
                case JobState.Rendering:
                    return task.IsPaused ? "paused" : "rendering";
                case JobState.Done:
                    return "video saved";
                case JobState.Failed:
                    return "this video failed";
                default:
                    return "waiting";
            }
        }

        public static string Percent(RenderTask task)
        {
            return (int)(task.Share * FullPercent) + "%";
        }

        public static string Speed(RenderTask task)
        {
            if (task.State != JobState.Rendering
                || task.FramesPerSecond <= 0)
            {
                return Nothing;
            }
            double times =
                task.FramesPerSecond / task.Ticket.Job.FramesPerSecond;
            return (int)task.FramesPerSecond + " fps ("
                + times.ToString("0.0", CultureInfo.InvariantCulture)
                + "×)";
        }

        public static string TimeLeft(RenderTask task)
        {
            return TimeText.About(task.SecondsLeft) + " left";
        }

        public static string Result(RenderTask task)
        {
            return SizeText.Of(task.Bytes)
                + " · " + SoundAdvice.Lufs(task.Sound)
                + " · peak " + SoundAdvice.Peak(task.Sound);
        }
    }
}
