using System;
using System.Diagnostics;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The loudness numbers, a bar for each ear and what they mean.
    public sealed class SoundView : IDisposable
    {
        public const float HeightUnits = 71f;

        private const float NameUnits = 13f;
        private const float NumberUnits = 18f;
        private const float BarTopUnits = 37f;
        private const float BarUnits = 5f;
        private const float BarStepUnits = 9f;
        private const float AdviceUnits = 14f;
        private const double LowestDecibels = -40.0;
        private const double CloseToMost = -1.0;
        private const double FallPerSecond = 1.2;

        private readonly Studio studio;
        private readonly Surface words;
        private readonly double[] shown = new double[2];
        private readonly Stopwatch frame = Stopwatch.StartNew();
        private string shownWords = string.Empty;

        public SoundView(Studio studio)
        {
            this.studio = studio;
            words = new Surface(Paint);
        }

        public void Place(RectangleF place)
        {
            words.Place = Rectangle.Round(place);
        }

        public void Draw(Stage stage, float unit)
        {
            SoundReading? sound = studio.Sound;
            string now = SoundAdvice.Lufs(sound)
                + SoundAdvice.Peak(sound) + SoundAdvice.Text(sound);
            if (now != shownWords)
            {
                shownWords = now;
                words.Change();
            }
            words.Draw(stage, unit);
            double seconds = frame.Elapsed.TotalSeconds;
            frame.Restart();
            DrawBar(stage, unit, 0, sound?.Left ?? 0, seconds);
            DrawBar(stage, unit, 1, sound?.Right ?? 0, seconds);
        }

        public void Dispose()
        {
            words.Dispose();
        }

        // Rises at once and falls slowly, so short sounds can be seen.
        private void DrawBar(Stage stage, float unit,
            int side, double level, double seconds)
        {
            double decibels = SoundReading.Decibels(level);
            double share = Math.Max(0, Math.Min(1,
                1 - (decibels / LowestDecibels)));
            shown[side] = Math.Max(
                share, shown[side] - (FallPerSecond * seconds));
            RectangleF place = words.Place;
            float height = BarUnits * unit;
            RectangleF bar = new RectangleF(place.X, place.Y
                + ((BarTopUnits + (side * BarStepUnits)) * unit),
                place.Width, height);
            stage.Fill(bar, Theme.Groove, height / 2);
            bar.Width *= (float)shown[side];
            if (bar.Width > height)
            {
                stage.Fill(bar, ColourOf(decibels), height / 2);
            }
        }

        private static Color ColourOf(double decibels)
        {
            if (decibels > 0)
            {
                return Theme.Bad;
            }
            return decibels > CloseToMost ? Theme.Warn : Theme.Accent;
        }

        private void Paint(Painter painter)
        {
            SoundReading? sound = studio.Sound;
            AdviceKind kind = SoundAdvice.Judge(sound);
            RectangleF place = painter.Place;
            RectangleF left = new RectangleF(
                place.X, place.Y, place.Width / 2, place.Height);
            RectangleF right = left;
            right.X = left.Right;
            Number(painter, left, "loudness",
                SoundAdvice.Lufs(sound), Theme.Text);
            Number(painter, right, "highest peak", SoundAdvice.Peak(sound),
                kind == AdviceKind.Crackles ? Theme.Bad : Theme.Text);
            float height = painter.Units(AdviceUnits);
            painter.Text(SoundAdvice.Text(sound), new RectangleF(place.X,
                place.Bottom - height, place.Width, height), ColourOf(kind));
        }

        private static void Number(Painter painter, RectangleF place,
            string name, string value, Color colour)
        {
            place.Height = painter.Units(NameUnits);
            painter.Text(name, place, Theme.Muted);
            place.Y = place.Bottom;
            place.Height = painter.Units(NumberUnits);
            painter.Text(value, place, colour,
                StringAlignment.Near, true, 14f);
        }

        private static Color ColourOf(AdviceKind kind)
        {
            switch (kind)
            {
                case AdviceKind.Crackles: return Theme.Bad;
                case AdviceKind.TurnedDown: return Theme.Warn;
                case AdviceKind.Good: return Theme.Good;
                default: return Theme.Muted;
            }
        }
    }
}
