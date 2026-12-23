using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Scrolls, zooms, seeks and drags on the waveform of a 5 minute song.
    public static class StripCheck
    {
        private const int SongMs = 5 * 60 * 1000;
        private const int StepMs = 4;
        private const int Frames = 600;
        private const double MostMs = 2.0;
        private const float Unit = 1080f / 506f;

        public static void Run(HiddenScreen screen, Report report)
        {
            Random random = new Random(1);
            WaveLevels levels = new WaveLevels(Enumerable.Range(0, SongMs / StepMs)
                .Select(_ => (float)random.NextDouble()).ToArray(), StepMs);
            WaveMarks marks = new WaveMarks(
                new[] { new SongSpan(100_000, 110_000) },
                Enumerable.Range(1, 60).Select(index => index * 4_500).ToArray(),
                Enumerable.Range(1, 60).Select(index => index * 4_700).ToArray());
            ClipRange clip = new ClipRange(SongMs);
            using WaveStrip strip = new WaveStrip(clip);
            Rectangle place = new Rectangle(31, 834, 1228, 141);
            strip.Resize(place, Unit);
            int songMs = 0;
            strip.Sought += wanted => songMs = wanted;
            void Draw() => screen.Draw(
                stage => strip.Draw(stage, Unit, levels, marks, songMs));

            Draw();
            screen.Finish();
            byte[] first = screen.Read();
            int uploads = UploadCounter.Count;
            Stopwatch clock = new Stopwatch();
            double slowest = 0;
            for (int frame = 0; frame < Frames; frame++)
            {
                Act(strip, place, frame, random);
                double before = clock.Elapsed.TotalMilliseconds;
                clock.Start();
                Draw();
                screen.Finish();
                clock.Stop();
                slowest = Math.Max(slowest, clock.Elapsed.TotalMilliseconds - before);
            }
            double usual = clock.Elapsed.TotalMilliseconds / Frames;
            report.Check("the waveform changed while it was used",
                !first.SequenceEqual(screen.Read()) && !clip.IsWhole && songMs > 0,
                clip.Text + ", at " + songMs);
            report.Check("moving, zooming and dragging uploads no picture",
                UploadCounter.Count == uploads, UploadCounter.Count - uploads + " uploads");
            report.Check("drawing the waveform takes under 2 ms", usual < MostMs,
                usual.ToString("0.00") + " ms, slowest " + slowest.ToString("0.00"));
        }

        private static void Act(WaveStrip strip, Rectangle place, int frame, Random random)
        {
            const int perAction = 100;
            PointF Middle() => new PointF(
                place.X + (float)(random.NextDouble() * place.Width), place.Y + 75);
            PointF spot = Middle();
            switch (frame / perAction)
            {
                case 0:
                    DragLabel(strip, place, frame, place.Left + 5, 2);
                    break;
                case 1:
                    DragLabel(strip, place, frame - perAction, place.Right - 5, -2);
                    break;
                case 2:
                    strip.Wheel(spot, 1, true);
                    break;
                case 3:
                    strip.Wheel(spot, random.Next(-2, 3), false);
                    break;
                case 4:
                    strip.MouseDown(spot);
                    strip.MouseMove(Middle());
                    strip.MouseUp();
                    break;
                default:
                    strip.Wheel(spot, -1, true);
                    break;
            }
        }

        private static void DragLabel(
            WaveStrip strip, Rectangle place, int step, int from, int pixels)
        {
            const int labelMiddle = 12;
            const int last = 99;
            PointF spot = new PointF(from + (step * pixels), place.Y + labelMiddle);
            if (step == 0)
            {
                strip.MouseDown(spot);
            }
            strip.MouseMove(spot);
            if (step == last)
            {
                strip.MouseUp();
            }
        }
    }
}
