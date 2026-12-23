using System;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Messages;

namespace NekiPlus.Runtime.Rendering
{
    public static class WorkerReport
    {
        public static void Progress(
            double share, double framesPerSecond)
        {
            Say(ReportLines.Progress(share, framesPerSecond));
        }

        public static void Score(string totals)
        {
            Say(ReportLines.Score(totals));
        }

        public static void Mistakes(ReplayMistakes mistakes)
        {
            Say(ReportLines.Mistakes(mistakes));
        }

        public static void Speed(double speed)
        {
            Say(ReportLines.Speed(speed));
        }

        public static void Sound(SoundReading sound)
        {
            Say(ReportLines.Sound(sound));
        }

        public static void Done()
        {
            Say(ReportLines.Done);
        }

        public static void Failed(Exception problem)
        {
            Say(ReportLines.Failed(string.IsNullOrEmpty(problem.Message)
                ? problem.GetBaseException().Message
                : problem.Message));
        }

        private static void Say(string line)
        {
            Console.Out.WriteLine(line);
            Console.Out.Flush();
        }
    }
}
