using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NekiPlus.Runtime.Rendering.Audio;

namespace NekiPlus.Runtime.Rendering.Messages
{
    // What the hidden neki says to the neki the player is using.
    public static class ReportLines
    {
        public const string Done = "done";

        private const string ProgressWord = "progress";
        private const string ScoreWord = "score";
        private const string MistakesWord = "mistakes";
        private const string SpeedWord = "speed";
        private const string SoundWord = "sound";
        private const string FailedWord = "failed";
        private const char Divider = '|';

        public static string Progress(
            double share, double framesPerSecond)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "{0} {1:0.0000} {2:0.0}",
                ProgressWord, share, framesPerSecond);
        }

        public static string Score(string totals)
        {
            return ScoreWord + " " + totals;
        }

        public static string Mistakes(ReplayMistakes mistakes)
        {
            return MistakesWord + " "
                + Text(mistakes.SliderBreaks)
                + " " + Divider + " "
                + Text(mistakes.Misses);
        }

        public static string Speed(double speed)
        {
            return SpeedWord + " "
                + speed.ToString("R", CultureInfo.InvariantCulture);
        }

        public static string Sound(SoundReading sound)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "{0} {1:0.00} {2:0.00} {3:0.0000} {4:0.0000}", SoundWord,
                sound.Lufs, sound.Peak, sound.Left, sound.Right);
        }

        public static string Failed(string reason)
        {
            return FailedWord + " "
                + reason.Replace('\r', ' ').Replace('\n', ' ');
        }

        // A line that makes no sense changes nothing.
        public static void Read(string line, RunNews news)
        {
            string word = line.Split(' ')[0];
            string rest = line.Substring(word.Length).Trim();
            switch (word)
            {
                case ProgressWord:
                    ReadProgress(rest, news);
                    break;
                case MistakesWord:
                    news.Mistakes = MistakesIn(rest) ?? news.Mistakes;
                    break;
                case SpeedWord:
                    news.Speed = Numbers(rest, 1)?[0] ?? news.Speed;
                    break;
                case SoundWord:
                    news.Sound = SoundIn(rest) ?? news.Sound;
                    break;
                case Done:
                    news.IsDone |= rest.Length == 0;
                    break;
                case FailedWord:
                    news.Problem = rest;
                    break;
            }
        }

        private static void ReadProgress(string text, RunNews news)
        {
            if (Numbers(text, 2) is double[] numbers)
            {
                news.Share = numbers[0];
                news.FramesPerSecond = numbers[1];
            }
        }

        private static SoundReading? SoundIn(string text)
        {
            return Numbers(text, 4) is double[] numbers
                ? new SoundReading(
                    numbers[0], numbers[1], numbers[2], numbers[3])
                : null;
        }

        private static ReplayMistakes? MistakesIn(string text)
        {
            string[] halves = text.Split(Divider);
            if (halves.Length != 2)
            {
                return null;
            }
            List<int>? sliderBreaks = Times(halves[0]);
            List<int>? misses = Times(halves[1]);
            return sliderBreaks == null || misses == null
                ? null : new ReplayMistakes(misses, sliderBreaks);
        }

        private static string Text(IEnumerable<int> times)
        {
            return string.Join(" ", times.Select(time =>
                time.ToString(CultureInfo.InvariantCulture)));
        }

        private static List<int>? Times(string text)
        {
            List<int> times = new List<int>();
            foreach (string part in Parts(text))
            {
                if (!int.TryParse(part, NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out int time))
                {
                    return null;
                }
                times.Add(time);
            }
            return times;
        }

        private static double[]? Numbers(string text, int count)
        {
            string[] parts = Parts(text);
            if (parts.Length != count)
            {
                return null;
            }
            double[] numbers = new double[count];
            for (int place = 0; place < count; place++)
            {
                if (!double.TryParse(parts[place], NumberStyles.Float,
                        CultureInfo.InvariantCulture, out numbers[place])
                    || double.IsNaN(numbers[place])
                    || double.IsInfinity(numbers[place]))
                {
                    return null;
                }
            }
            return numbers;
        }

        private static string[] Parts(string text)
        {
            return text.Split(new[] { ' ' },
                StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
