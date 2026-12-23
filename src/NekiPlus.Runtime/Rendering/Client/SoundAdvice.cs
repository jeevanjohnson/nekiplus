using System;
using System.Globalization;
using NekiPlus.Runtime.Rendering.Audio;

namespace NekiPlus.Runtime.Rendering.Client
{
    // What the numbers of a sound mean for the person who uploads it.
    public static class SoundAdvice
    {
        public const string LufsUnit = " LUFS";
        public const string PeakUnit = " dB";

        private const double CloseEnough = 0.5;
        private const double QuietLufs = SoundReading.UsualLufs - 3;
        private const string Minus = "−";

        public static AdviceKind Judge(SoundReading? sound)
        {
            if (sound == null || sound.IsSilent)
            {
                return AdviceKind.Unknown;
            }
            if (sound.Peak > 0)
            {
                return AdviceKind.Crackles;
            }
            if (sound.Lufs > SoundReading.UsualLufs + CloseEnough)
            {
                return AdviceKind.TurnedDown;
            }
            return sound.Lufs < QuietLufs
                ? AdviceKind.Quiet : AdviceKind.Good;
        }

        public static string Text(SoundReading? sound)
        {
            switch (Judge(sound))
            {
                case AdviceKind.Crackles:
                    return "too loud: it will crackle. turn master down.";
                case AdviceKind.TurnedDown:
                    return "youtube will play this about "
                        + Plain(sound!.Lufs - SoundReading.UsualLufs)
                        + " dB quieter.";
                case AdviceKind.Quiet:
                    return "quieter than most videos.";
                case AdviceKind.Good:
                    return "a good level for youtube.";
                default:
                    return "play the preview to measure it.";
            }
        }

        public static string Lufs(SoundReading? sound)
        {
            return sound == null || sound.IsSilent
                ? "–" : Signed(sound.Lufs) + LufsUnit;
        }

        public static string Peak(SoundReading? sound)
        {
            return sound == null || sound.IsSilent
                ? "–" : Signed(sound.Peak) + PeakUnit;
        }

        private static string Signed(double number)
        {
            string sign = number < 0 ? Minus : "+";
            return sign + Plain(Math.Abs(number));
        }

        private static string Plain(double number)
        {
            return number.ToString("0.0", CultureInfo.InvariantCulture);
        }
    }
}
