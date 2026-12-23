using System;
using System.Collections.Generic;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Everything under the preview: playing, mistakes, zoom, the waveform,
    // what its marks mean and how loud the preview is.
    public sealed class WavePanel : IDisposable
    {
        public const float HeightUnits = 132f;

        private const float ButtonUnits = 20f;
        private const float StripUnits = 66f;
        private const float LineUnits = 14f;
        private const float GapUnits = 6f;
        private const float ClockUnits = 110f;
        private const float SliderUnits = 104f;
        private const int PlayButtons = 3;
        private const double ZoomInFactor = 0.5;
        private const double ZoomOutFactor = 2.0;
        private const double FullPercent = 100.0;

        private readonly Studio studio;
        private readonly WaveStrip strip;
        private readonly Surface clock;
        private readonly Surface controls;
        private readonly Surface legend;
        private readonly Surface volume;
        private string shownTime = string.Empty;
        private bool hadWave;
        private bool wasPaused;
        private bool wasZoomed;
        private int shownMistakes;

        public WavePanel(Studio studio)
        {
            this.studio = studio;
            strip = new WaveStrip(studio.Clip);
            clock = new Surface(painter => painter.Text(
                shownTime, painter.Place, Theme.SoftText));
            controls = new Surface(PaintControls);
            legend = new Surface(PaintLegend);
            volume = new Surface(PaintVolume);
            strip.Sought += studio.Player.Seek;
            strip.ClipMoving += legend.Change;
            strip.ClipMoved += EndClipMove;
        }

        public event Action? ClipChanged;

        public Surface[] Surfaces =>
            new[] { controls, clock, legend, volume };

        private int Mistakes =>
            studio.Misses.Count + studio.SliderBreaks.Count;

        public void Resize(RectangleF place, float unit)
        {
            float top = place.Top;
            RectangleF Next(float units)
            {
                RectangleF row = new RectangleF(
                    place.X, top, place.Width, units * unit);
                top += (units + GapUnits) * unit;
                return row;
            }
            RectangleF buttons = Next(ButtonUnits);
            controls.Place = Rectangle.Round(buttons);
            float before = (PlayButtons * (ButtonUnits + GapUnits))
                + GapUnits;
            clock.Place = Rectangle.Round(new RectangleF(
                buttons.X + (before * unit),
                buttons.Y, ClockUnits * unit, buttons.Height));
            strip.Resize(Rectangle.Round(Next(StripUnits)), unit);
            legend.Place = Rectangle.Round(Next(LineUnits));
            volume.Place = Rectangle.Round(Next(LineUnits));
        }

        public void Update()
        {
            string time = TimeText.ExactClock(studio.Player.SongMs)
                + " / " + TimeText.Clock(studio.Clip.LengthMs);
            if (time != shownTime)
            {
                shownTime = time;
                clock.Change();
            }
            if (studio.Wave != null && !hadWave)
            {
                hadWave = true;
                studio.SongLengthKnown();
                strip.LengthChanged();
                legend.Change();
                ClipChanged?.Invoke();
            }
            if (studio.Player.IsPaused != wasPaused
                || strip.IsZoomed != wasZoomed
                || Mistakes != shownMistakes)
            {
                wasPaused = studio.Player.IsPaused;
                wasZoomed = strip.IsZoomed;
                shownMistakes = Mistakes;
                controls.Change();
            }
            strip.Follow(studio.Player.SongMs);
        }

        public void Draw(Stage stage, float unit)
        {
            strip.Draw(stage, unit, studio.Wave, new WaveMarks(
                studio.Score.Map.Breaks, studio.Misses,
                studio.SliderBreaks), studio.Player.SongMs);
            foreach (Surface surface in Surfaces)
            {
                surface.Draw(stage, unit);
            }
        }

        public bool MouseDown(PointF point)
        {
            return strip.MouseDown(point);
        }

        public bool MouseMove(PointF point)
        {
            return strip.MouseMove(point);
        }

        public void MouseUp()
        {
            strip.MouseUp();
        }

        public void Wheel(PointF point, int clicks, bool withControl)
        {
            strip.Wheel(point, clicks, withControl);
        }

        public void Dispose()
        {
            strip.Dispose();
        }

        private void EndClipMove()
        {
            studio.CheckDisk();
            legend.Change();
            ClipChanged?.Invoke();
        }

        private void PaintControls(Painter painter)
        {
            float gap = painter.Units(GapUnits);
            RectangleF spot = painter.Place;
            spot.Width = spot.Height;
            painter.Pill(string.Empty, spot,
                () => studio.Player.Seek(studio.Clip.StartMs));
            WaveIcons.Skip(painter, spot, true);
            spot.X = spot.Right + gap;
            painter.Pill(string.Empty, spot,
                studio.Player.TogglePause, PillKind.Picked);
            WaveIcons.PlayOrPause(painter, spot, studio.Player.IsPaused);
            spot.X = spot.Right + gap;
            painter.Pill(string.Empty, spot,
                () => studio.Player.Seek(studio.Clip.EndMs));
            WaveIcons.Skip(painter, spot, false);
            PaintRightControls(painter, gap);
        }

        private void PaintRightControls(Painter painter, float gap)
        {
            RectangleF place = painter.Place;
            float right = place.Right;
            void Button(string text, float width, Action press, bool isOn)
            {
                painter.Pill(text, new RectangleF(right - width, place.Y,
                    width, place.Height), press, PillKind.Plain, isOn);
                right -= width + gap;
            }
            Button("+", place.Height,
                () => strip.ZoomBy(ZoomInFactor), true);
            Button("−", place.Height,
                () => strip.ZoomBy(ZoomOutFactor), strip.IsZoomed);
            right -= gap;
            foreach ((string text, bool isNext) in new[]
            {
                ("mistake ›", true), ("‹ mistake", false),
            })
            {
                Button(text, painter.PillWidth(text),
                    () => studio.GoToMistake(isNext), Mistakes > 0);
            }
        }

        private void PaintLegend(Painter painter)
        {
            RectangleF place = painter.Place;
            float left = place.X;
            foreach ((string name, Color colour) in Meanings())
            {
                float tick = painter.Units(1.8f);
                float height = painter.Units(8f);
                painter.Fill(new RectangleF(left, place.Y
                    + ((place.Height - height) / 2), tick, height), colour);
                left += tick + painter.Units(4f);
                float width = painter.WidthOf(name) + painter.Units(2f);
                painter.Text(name, new RectangleF(
                    left, place.Y, width, place.Height), Theme.Muted);
                left += width + painter.Units(9f);
            }
            PaintRange(painter, place);
        }

        private IEnumerable<(string, Color)> Meanings()
        {
            yield return ("miss", Theme.Bad);
            if (studio.Score.Replay.Mode == ReplayFile.OsuMode)
            {
                yield return ("slider break", Theme.Warn);
            }
            yield return ("break", Theme.Good);
        }

        private void PaintRange(Painter painter, RectangleF place)
        {
            if (studio.Clip.IsWhole)
            {
                painter.Text("the whole map. drag start or end to cut it",
                    place, Theme.Muted, StringAlignment.Far);
                return;
            }
            const string undo = "use whole map";
            float width = painter.WidthOf(undo) + painter.Units(2f);
            painter.Pill(undo, new RectangleF(place.Right - width,
                place.Y, width, place.Height), UseWholeMap, PillKind.Link);
            place.Width -= width + painter.Units(GapUnits);
            painter.Text("clip " + studio.Clip.Text, place,
                Theme.SoftText, StringAlignment.Far);
        }

        private void UseWholeMap()
        {
            studio.Clip.Reset();
            EndClipMove();
        }

        private void PaintVolume(Painter painter)
        {
            const string name = "preview volume";
            RectangleF place = painter.Place;
            float gap = painter.Units(GapUnits);
            painter.Text(name, place, Theme.Muted);
            RectangleF slider = new RectangleF(
                place.X + painter.WidthOf(name) + gap, place.Y,
                painter.Units(SliderUnits), place.Height);
            painter.Slider(slider,
                studio.Player.Volume / FullPercent, SetVolume);
            painter.Text("only what you hear now, never in the video",
                RectangleF.FromLTRB(slider.Right + gap, place.Y,
                    place.Right, place.Bottom), Theme.Muted);
        }

        private void SetVolume(double share)
        {
            studio.Player.SetVolume((int)Math.Round(share * FullPercent));
            volume.Change();
        }
    }
}
