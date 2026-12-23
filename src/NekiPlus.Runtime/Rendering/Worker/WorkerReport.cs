using System;
using System.Globalization;
using NekiPlus.Runtime.Rendering.Audio;

namespace NekiPlus.Runtime.Rendering
{
    public static class WorkerReport
    {
        public const string ProgressWord = "progress";
        public const string ScoreWord = "score";
        public const string MissesWord = "misses";
        public const string SliderBreaksWord = "sliderbreaks";
        public const string SpeedWord = "speed";
        public const string SoundWord = "sound";
        public const string DoneWord = "done";
        public const string FailedWord = "failed";

        public static void Progress(
            double share, double framesPerSecond)
        {
            Say(string.Format(CultureInfo.InvariantCulture,
                "{0} {1:0.0000} {2:0.0}",
                ProgressWord, share, framesPerSecond));
        }

        public static void Score(string totals)
        {
            Say(ScoreWord + " " + totals);
        }

        public static void Mistakes(ReplayMistakes mistakes)
        {
            Say(SliderBreaksWord + " "
                + string.Join(" ", mistakes.SliderBreaks));
            Say(MissesWord + " " + string.Join(" ", mistakes.Misses));
        }

        public static void Speed(double speed)
        {
            Say(SpeedWord + " "
                + speed.ToString("R", CultureInfo.InvariantCulture));
        }

        public static void Sound(SoundReading sound)
        {
            Say(string.Format(CultureInfo.InvariantCulture,
                "{0} {1:0.00} {2:0.00} {3:0.0000} {4:0.0000}", SoundWord,
                sound.Lufs, sound.Peak, sound.Left, sound.Right));
        }

        public static void Done()
        {
            Say(DoneWord);
        }

        public static void Failed(Exception problem)
        {
            string text = problem.GetBaseException().Message;
            if (!string.IsNullOrEmpty(problem.Message))
            {
                text = problem.Message;
            }
            Say(FailedWord + " " + text
                .Replace('\r', ' ').Replace('\n', ' '));
        }

        private static void Say(string line)
        {
            Console.Out.WriteLine(line);
            Console.Out.Flush();
        }
    }
}
