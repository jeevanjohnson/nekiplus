using System;
using System.Collections.Generic;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The song with its marks, the playhead and the start and end handles.
    // Nothing here is painted again while the mouse moves: every frame only
    // places finished pictures and plain boxes.
    public sealed class WaveStrip : IDisposable
    {
        private const float LabelUnits = 12f;
        private const float LabelWidthUnits = 27f;
        private const float ReachUnits = 4f;
        private const float MarkUnits = 6f;
        private const float MarkWidthUnits = 1.8f;
        private const float GapUnits = 2f;
        private const double WheelZoom = 0.8;
        private const double ScrollShare = 0.12;

        private readonly ClipRange clip;
        private readonly WaveDrawer drawer = new WaveDrawer();
        private readonly Surface loading;
        private readonly Surface startLabel;
        private readonly Surface endLabel;
        private WaveZoom zoom;
        private RectangleF place;
        private RectangleF wave;
        private RectangleF lane;
        private WaveGrip grip = new WaveGrip(0, 0);
        private WaveHandle held;
        private double heldOffsetMs;
        private bool isSeeking;
        private double followedMs;

        public WaveStrip(ClipRange clip)
        {
            this.clip = clip;
            zoom = new WaveZoom(clip.LengthMs);
            loading = new Surface(painter => painter.Text(
                "reading the song…", painter.Place,
                Theme.Muted, StringAlignment.Center));
            startLabel = Label("start");
            endLabel = Label("end");
        }

        public event Action<int>? Sought;

        public event Action? ClipMoving;

        public event Action? ClipMoved;

        public bool IsZoomed => !zoom.IsWhole;

        private bool IsDragging => isSeeking || held != WaveHandle.None;

        public void Resize(RectangleF newPlace, float unit)
        {
            place = newPlace;
            float label = LabelUnits * unit;
            float gap = GapUnits * unit;
            float marks = MarkUnits * unit;
            lane = new RectangleF(place.X,
                place.Bottom - marks, place.Width, marks);
            wave = RectangleF.FromLTRB(place.Left,
                place.Top + label + gap, place.Right, lane.Top - gap);
            float width = LabelWidthUnits * unit;
            grip = new WaveGrip(width, ReachUnits * unit);
            Rectangle size = new Rectangle(0, 0, (int)width, (int)label);
            startLabel.Place = size;
            endLabel.Place = size;
            loading.Place = Rectangle.Round(wave);
        }

        public void LengthChanged()
        {
            zoom = new WaveZoom(clip.LengthMs);
        }

        // Scrolling away from the playhead must not jump straight back.
        public void Follow(double songMs)
        {
            if (zoom.Shows(followedMs) && !IsDragging)
            {
                zoom.Follow(songMs);
            }
            followedMs = songMs;
        }

        public void ZoomBy(double factor)
        {
            const double middle = 0.5;
            zoom.Zoom(factor, zoom.Shows(followedMs)
                ? zoom.ShareOf(followedMs) : middle);
        }

        public bool MouseDown(PointF point)
        {
            if (!place.Contains(point))
            {
                return false;
            }
            held = grip.At(point.X, At(clip.StartMs), At(clip.EndMs),
                point.Y < wave.Top);
            if (held == WaveHandle.None)
            {
                isSeeking = true;
                Seek(point);
                return true;
            }
            int handleMs = held == WaveHandle.Start
                ? clip.StartMs : clip.EndMs;
            heldOffsetMs = handleMs - MsAt(point);
            return true;
        }

        public bool MouseMove(PointF point)
        {
            if (isSeeking)
            {
                Seek(point);
            }
            else if (held != WaveHandle.None)
            {
                MoveHandle((int)(MsAt(point) + heldOffsetMs));
            }
            return IsDragging;
        }

        public void MouseUp()
        {
            bool wasMoving = held != WaveHandle.None;
            isSeeking = false;
            held = WaveHandle.None;
            if (wasMoving)
            {
                ClipMoved?.Invoke();
            }
        }

        public void Wheel(PointF point, int clicks, bool withControl)
        {
            if (!place.Contains(point))
            {
                return;
            }
            if (withControl)
            {
                zoom.Zoom(Math.Pow(WheelZoom, clicks),
                    (point.X - wave.X) / wave.Width);
                return;
            }
            zoom.Scroll(-clicks * ScrollShare);
        }

        public void Draw(Stage stage, float unit,
            WaveLevels? levels, WaveMarks marks, int songMs)
        {
            if (levels == null)
            {
                loading.Draw(stage, unit);
            }
            else
            {
                drawer.Draw(stage, wave, unit, levels, zoom, clip, songMs);
            }
            foreach (SongSpan pause in marks.Breaks)
            {
                DrawBreak(stage, pause);
            }
            float width = MarkWidthUnits * unit;
            DrawMarks(stage, marks.SliderBreaks, width, Theme.Warn);
            DrawMarks(stage, marks.Misses, width, Theme.Bad);
            DrawPlayhead(stage, unit, songMs);
            DrawHandles(stage, unit);
        }

        public void Dispose()
        {
            drawer.Dispose();
            loading.Dispose();
            startLabel.Dispose();
            endLabel.Dispose();
        }

        private static Surface Label(string text)
        {
            return new Surface(painter =>
            {
                painter.Box(painter.Place,
                    Theme.AccentHover, Theme.AccentHover, 99f);
                painter.Text(text, painter.Place, Theme.DarkText,
                    StringAlignment.Center, true, 8f);
            });
        }

        // Marks closer together than one pixel look like one.
        private void DrawMarks(Stage stage, IReadOnlyList<int> times,
            float width, Color colour)
        {
            float last = float.MinValue;
            foreach (int time in times)
            {
                float at = At(time);
                if (zoom.Shows(time) && at - last >= 1f)
                {
                    last = at;
                    stage.Fill(new RectangleF(at - (width / 2), lane.Y,
                        width, lane.Height), colour, width / 2);
                }
            }
        }

        private void DrawPlayhead(Stage stage, float unit, int songMs)
        {
            if (zoom.Shows(songMs))
            {
                float width = Math.Max(1f, unit);
                stage.Fill(new RectangleF(At(songMs) - (width / 2),
                    wave.Y, width, lane.Bottom - wave.Y), Theme.Text);
            }
        }

        private void DrawHandles(Stage stage, float unit)
        {
            float width = Math.Max(2f, 1.4f * unit);
            float top = place.Y + (startLabel.Place.Height / 2f);
            RectangleF Line(float at) => new RectangleF(
                at, top, width, wave.Bottom - top);
            float label = startLabel.Place.Width;
            if (zoom.Shows(clip.StartMs))
            {
                float at = At(clip.StartMs);
                stage.Fill(Line(at), Theme.AccentHover);
                startLabel.DrawAt(stage, unit, new PointF(
                    Math.Min(at, place.Right - label), place.Y));
            }
            if (zoom.Shows(clip.EndMs))
            {
                float at = At(clip.EndMs);
                stage.Fill(Line(at - width), Theme.AccentHover);
                endLabel.DrawAt(stage, unit, new PointF(
                    Math.Max(at - label, place.X), place.Y));
            }
        }

        private void DrawBreak(Stage stage, SongSpan pause)
        {
            float left = Math.Max(lane.Left, At(pause.StartMs));
            float right = Math.Min(lane.Right, At(pause.EndMs));
            if (right > left)
            {
                float thin = lane.Height / 2;
                stage.Fill(RectangleF.FromLTRB(left, lane.Bottom - thin,
                    right, lane.Bottom), Theme.Good, thin / 2);
            }
        }

        private void MoveHandle(int songMs)
        {
            if (held == WaveHandle.Start)
            {
                clip.SetStart(songMs);
            }
            else
            {
                clip.SetEnd(songMs);
            }
            ClipMoving?.Invoke();
        }

        private void Seek(PointF point)
        {
            Sought?.Invoke(ClipRange.Within(
                (int)MsAt(point), 0, clip.LengthMs));
        }

        private float At(double songMs)
        {
            return wave.X + (float)(wave.Width * zoom.ShareOf(songMs));
        }

        private double MsAt(PointF point)
        {
            return zoom.MsAt((point.X - wave.X) / wave.Width);
        }
    }
}
