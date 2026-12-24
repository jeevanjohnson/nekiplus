using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Draws controls and remembers where they can be pressed. Sizes are in
    // units: a wide screen is 900 by 506 units at any resolution.
    public sealed class Painter
    {
        public const float TextUnits = 9f;
        public const float PillUnits = 17f;

        private const float ScreenHeightUnits = 506f;
        private const float ScreenWidthUnits = 900f;
        private const float PillPadUnits = 8f;

        private readonly Graphics graphics;
        private readonly float unit;
        private readonly List<HitArea> areas;
        private readonly RectangleF? hot;
        private RectangleF visible;

        public Painter(Graphics graphics, RectangleF place, float unit,
            List<HitArea> areas, RectangleF? hot)
        {
            this.graphics = graphics;
            this.unit = unit;
            this.areas = areas;
            this.hot = hot;
            Place = place;
            visible = place;
        }

        public RectangleF Place { get; }

        public static float UnitFor(Size screen)
        {
            return Math.Min(UnitForHeight(screen.Height),
                screen.Width / ScreenWidthUnits);
        }

        public static float UnitForHeight(int height)
        {
            return height / ScreenHeightUnits;
        }

        public float Units(float units)
        {
            return units * unit;
        }

        // Nothing painted by "paint" shows or can be pressed outside "part".
        public void Within(RectangleF part, Action paint)
        {
            RectangleF before = visible;
            visible = RectangleF.Intersect(visible, part);
            graphics.SetClip(visible);
            paint();
            visible = before;
            graphics.SetClip(visible);
        }

        public void Press(RectangleF place,
            Action<PointF>? press, Action<PointF>? drag = null,
            Action? rightPress = null)
        {
            RectangleF seen = RectangleF.Intersect(place, visible);
            if (seen.Width > 0 && seen.Height > 0)
            {
                areas.Add(new HitArea(seen, press, drag, rightPress));
            }
        }

        public bool IsHot(RectangleF place)
        {
            return hot is RectangleF spot
                && spot == RectangleF.Intersect(place, visible);
        }

        public void Fill(RectangleF place, Color colour)
        {
            using SolidBrush brush = new SolidBrush(colour);
            graphics.FillRectangle(brush, place);
        }

        public void Box(RectangleF place, Color fill, Color edge,
            float roundUnits)
        {
            using GraphicsPath path = Rounded(place, Units(roundUnits));
            using SolidBrush brush = new SolidBrush(fill);
            graphics.FillPath(brush, path);
            using Pen pen = new Pen(edge, LineWidth);
            graphics.DrawPath(pen, path);
        }

        // Goes evenly from the first colour to the last.
        public void Blend(RectangleF place, float roundUnits,
            LinearGradientMode direction, params Color[] colours)
        {
            using GraphicsPath path = Rounded(place, Units(roundUnits));
            using LinearGradientBrush brush = new LinearGradientBrush(
                place, colours[0], colours[0], direction)
            {
                // Or the far edge would start over with the first colour.
                WrapMode = WrapMode.TileFlipXY,
                InterpolationColors = new ColorBlend
                {
                    Colors = colours,
                    Positions = colours.Select((_, index) =>
                        index / (float)(colours.Length - 1)).ToArray(),
                },
            };
            graphics.FillPath(brush, path);
        }

        public void Dot(RectangleF place, Color colour)
        {
            using SolidBrush brush = new SolidBrush(colour);
            graphics.FillEllipse(brush, place);
        }

        public void RoundPicture(RectangleF place, Bitmap picture)
        {
            using TextureBrush brush = BrushOf(picture, place);
            graphics.FillEllipse(brush, place);
        }

        public void BoxPicture(
            RectangleF place, Bitmap picture, float roundUnits)
        {
            using TextureBrush brush = BrushOf(picture, place);
            using GraphicsPath path = Rounded(place, Units(roundUnits));
            graphics.FillPath(brush, path);
        }

        public void Shape(Color colour, params PointF[] corners)
        {
            using SolidBrush brush = new SolidBrush(colour);
            graphics.FillPolygon(brush, corners);
        }

        public void Stroke(Color colour, float units, params PointF[] points)
        {
            using Pen pen = RoundPen(colour, units);
            graphics.DrawLines(pen, points);
        }

        public void Text(string text, RectangleF place, Color colour,
            StringAlignment side = StringAlignment.Near,
            bool isBold = false, float units = TextUnits)
        {
            using SolidBrush brush = new SolidBrush(colour);
            using StringFormat format =
                new StringFormat(StringFormat.GenericTypographic)
                {
                    Alignment = side,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap,
                };
            graphics.DrawString(text, Typeface.Of(Units(units), isBold),
                brush, place, format);
        }

        public float ParagraphHeight(string text, float width)
        {
            return graphics.MeasureString(text,
                Typeface.Of(Units(TextUnits), false),
                (int)width, StringFormat.GenericTypographic).Height;
        }

        public void Paragraph(string text, RectangleF place, Color colour)
        {
            // Without a height no line is left out for being a hair too low.
            place.Height = 0;
            using SolidBrush brush = new SolidBrush(colour);
            graphics.DrawString(text, Typeface.Of(Units(TextUnits), false),
                brush, place, StringFormat.GenericTypographic);
        }

        public float WidthOf(string text, bool isBold = false,
            float units = TextUnits)
        {
            return graphics.MeasureString(text,
                Typeface.Of(Units(units), isBold), int.MaxValue,
                StringFormat.GenericTypographic).Width;
        }

        public float PillWidth(string text)
        {
            return WidthOf(text) + Units(PillPadUnits * 2);
        }

        public void Pill(string text, RectangleF place, Action press,
            PillKind kind = PillKind.Plain, bool isOn = true)
        {
            bool isHot = isOn && IsHot(place);
            if (kind != PillKind.Link)
            {
                Box(place, FillOf(kind, isHot), EdgeOf(kind, isHot),
                    PillUnits);
            }
            Text(text, place, isOn ? TextOf(kind, isHot) : Theme.LineHover,
                StringAlignment.Center);
            if (isOn)
            {
                Press(place, _ => press());
            }
        }

        // The one thing to do next, like the launcher's launch button.
        public void MainButton(string text, RectangleF place,
            Action press, bool isOn = true)
        {
            bool isHot = isOn && IsHot(place);
            Box(place, isOn ? FillOf(PillKind.Picked, isHot) : Theme.Glass,
                isOn ? EdgeOf(PillKind.Picked, isHot) : Theme.Line, 99f);
            Text(text, place, isOn ? Theme.Text : Theme.LineHover,
                StringAlignment.Center, true, 11.5f);
            if (isOn)
            {
                Press(place, _ => press());
            }
        }

        public void Segments(RectangleF place,
            IReadOnlyList<string> names, int picked, Action<int> pick)
        {
            Box(place, Theme.Glass, Theme.Line, 99f);
            float gap = Units(2f);
            float width = (place.Width - (gap * 2)) / names.Count;
            for (int index = 0; index < names.Count; index++)
            {
                int wanted = index;
                RectangleF part = new RectangleF(
                    place.X + gap + (index * width), place.Y + gap,
                    width, place.Height - (gap * 2));
                bool isPicked = index == picked;
                if (isPicked)
                {
                    Box(part, Theme.AccentGlass, Theme.AccentLine, 99f);
                }
                Text(names[index], part,
                    isPicked ? Theme.AccentHover
                        : IsHot(part) ? Theme.Text : Theme.SoftText,
                    StringAlignment.Center);
                Press(part, _ => pick(wanted));
            }
        }

        public void ThinBar(RectangleF place, double share)
        {
            RectangleF done = place;
            done.Width *= (float)share;
            Box(place, Theme.LineHover, Color.Transparent, 99f);
            Within(done, () =>
                Box(place, Theme.Accent, Color.Transparent, 99f));
        }

        // Turns while the mouse is dragged up or down.
        public void Knob(string label, RectangleF place, int percent,
            Action<int> change)
        {
            const int most = 100;
            const float startAngle = 135f;
            const float fullTurn = 270f;
            float size = Units(34f);
            RectangleF ring = new RectangleF(
                place.X + ((place.Width - size) / 2),
                place.Y + Units(2f), size, size);
            using Pen track = RoundPen(Theme.Groove, 2.4f);
            using Pen filled = RoundPen(IsHot(place)
                ? Theme.AccentHover : Theme.Accent, 2.4f);
            graphics.DrawArc(track, ring, startAngle, fullTurn);
            if (percent > 0)
            {
                graphics.DrawArc(filled, ring,
                    startAngle, fullTurn * percent / most);
            }
            Text(percent.ToString(CultureInfo.InvariantCulture), ring,
                Theme.Text, StringAlignment.Center, true, 10.5f);
            Text(label, RectangleF.FromLTRB(place.Left, ring.Bottom,
                place.Right, place.Bottom),
                Theme.SoftText, StringAlignment.Center);
            float grabbedAt = 0;
            Press(place, point => grabbedAt = point.Y, point =>
                change(Math.Max(0, Math.Min(most, percent + (int)Math.Round(
                    (grabbedAt - point.Y) / unit)))));
        }

        public void Slider(RectangleF place, double share,
            Action<double> change)
        {
            float height = Units(2.4f);
            float knob = Units(8f);
            RectangleF line = new RectangleF(place.X + (knob / 2),
                place.Y + ((place.Height - height) / 2),
                place.Width - knob, height);
            Color colour = IsHot(place)
                ? Theme.AccentHover : Theme.Accent;
            float at = line.X + (float)(line.Width * share);
            PointF Point(float x) => new PointF(
                x, place.Y + (place.Height / 2));
            Stroke(Theme.Groove, 2.4f, Point(line.X), Point(line.Right));
            Stroke(colour, 2.4f, Point(line.X), Point(at));
            Dot(new RectangleF(at - (knob / 2),
                place.Y + ((place.Height - knob) / 2), knob, knob), colour);
            Action<PointF> move = point => change(Math.Max(0,
                Math.Min(1, (point.X - line.X) / line.Width)));
            Press(place, move, move);
        }

        public void Choice(string text, RectangleF place, Action press)
        {
            bool isHot = IsHot(place);
            Box(place, FillOf(PillKind.Plain, isHot),
                EdgeOf(PillKind.Plain, isHot), 99f);
            float pad = Units(PillPadUnits);
            float arrow = Units(5f);
            Text(text, RectangleF.FromLTRB(place.X + pad, place.Y,
                place.Right - arrow - (pad * 2), place.Bottom),
                Theme.Text);
            float left = place.Right - pad - arrow;
            float top = place.Y + (place.Height / 2) - (arrow / 4);
            Stroke(Theme.Muted, 1.1f, new PointF(left, top),
                new PointF(left + (arrow / 2), top + (arrow / 2)),
                new PointF(left + arrow, top));
            Press(place, _ => press());
        }

        public void Entry(string text, RectangleF place, bool isGood,
            string hint = "")
        {
            Box(place, Theme.Glass,
                isGood ? Theme.AccentLineHover : Theme.Bad, 99f);
            place.Inflate(-Units(PillPadUnits), 0);
            Text(text + "|", place, Theme.Text);
            if (text.Length == 0)
            {
                place.X += Units(4f);
                Text(hint, place, Theme.Muted);
            }
        }

        private float LineWidth => Math.Max(1f, Units(0.5f));

        private static Color FillOf(PillKind kind, bool isHot)
        {
            if (kind == PillKind.Picked)
            {
                return isHot ? Theme.AccentGlassHover : Theme.AccentGlass;
            }
            return isHot ? Theme.GlassHover : Theme.Glass;
        }

        private static Color EdgeOf(PillKind kind, bool isHot)
        {
            switch (kind)
            {
                case PillKind.Picked:
                    return isHot ? Theme.AccentLineHover : Theme.AccentLine;
                case PillKind.Danger when isHot:
                    return Theme.Bad;
                default:
                    return isHot ? Theme.LineHover : Theme.Line;
            }
        }

        private static Color TextOf(PillKind kind, bool isHot)
        {
            switch (kind)
            {
                case PillKind.Picked:
                    return Theme.AccentHover;
                case PillKind.Danger when isHot:
                    return Theme.Bad;
                case PillKind.Link:
                    return isHot ? Theme.AccentHover : Theme.Accent;
                default:
                    return isHot ? Theme.Text : Theme.SoftText;
            }
        }

        private Pen RoundPen(Color colour, float units)
        {
            return new Pen(colour, Units(units))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round,
            };
        }

        private static TextureBrush BrushOf(
            Bitmap picture, RectangleF place)
        {
            TextureBrush brush = new TextureBrush(picture);
            brush.TranslateTransform(place.X, place.Y);
            brush.ScaleTransform(place.Width / picture.Width,
                place.Height / picture.Height);
            return brush;
        }

        // Half a line inside, so the edge is not cut off at the border.
        private GraphicsPath Rounded(RectangleF place, float round)
        {
            place.Inflate(-LineWidth / 2, -LineWidth / 2);
            float size = Math.Min(
                round * 2, Math.Min(place.Width, place.Height));
            float right = place.Right - size;
            float bottom = place.Bottom - size;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(place.X, place.Y, size, size, 180, 90);
            path.AddArc(right, place.Y, size, size, 270, 90);
            path.AddArc(right, bottom, size, size, 0, 90);
            path.AddArc(place.X, bottom, size, size, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
