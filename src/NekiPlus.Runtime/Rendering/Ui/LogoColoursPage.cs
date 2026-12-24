using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using NekiPlus.Runtime.Logo;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A colour picker at the right. It shows the logo too, because neki's
    // options can cover the real one.
    public sealed class LogoColoursPage : IPage
    {
        private const float WidthUnits = 230f;
        private const float MarginUnits = 8f;
        private const float PadUnits = 13f;
        private const float RoundUnits = 14f;
        private const float GapUnits = 6f;
        private const float StepUnits = 11f;
        private const float TitleUnits = 26f;
        private const float TitleSize = 21f;
        private const float RowUnits = 20f;
        private const float LineUnits = 13f;
        private const float BarUnits = 11f;
        private const float DotUnits = 9f;
        private const float KnobUnits = 14f;
        private const float RingUnits = 2f;
        private const float AreaRoundUnits = 8f;
        private const float HexUnits = 72f;
        private const float PreviewUnits = 76f;

        private static readonly Color[] Hues =
        {
            Color.Red, Color.Yellow, Color.Lime, Color.Cyan,
            Color.Blue, Color.Magenta, Color.Red,
        };

        private readonly LogoColourEditor editor;
        private readonly ColourTyping typing;
        private readonly LogoPicture logo;
        private readonly Action close;
        private readonly Surface surface;
        private readonly SurfaceGroup surfaces;
        private readonly Backdrop backdrop = new Backdrop();
        private readonly Picture preview = new Picture();
        private readonly SlideIn slide = new SlideIn();
        private LogoColours? previewed;

        public LogoColoursPage(LogoColourEditor editor,
            LogoPicture logo, Action close)
        {
            this.editor = editor;
            this.logo = logo;
            this.close = close;
            typing = new ColourTyping(editor);
            surface = new Surface(Paint);
            surfaces = new SurfaceGroup(surface);
        }

        public void Draw(Stage stage)
        {
            float unit = Painter.UnitFor(stage.Size);
            float margin = MarginUnits * unit;
            float width = WidthUnits * unit;
            surface.Place = Rectangle.Round(new RectangleF(
                stage.Size.Width - margin - width, margin,
                width, stage.Size.Height - (margin * 2)));
            RectangleF now = surface.Place;
            now.X += slide.Left() * (width + margin);
            backdrop.Draw(stage, now, RoundUnits * unit);
            surface.DrawAt(stage, unit, now.Location);
            DrawPreview(stage, now, unit);
        }

        // Only the buttons close it, so a missed click loses no work.
        public void MouseDown(PointF point)
        {
            typing.Close();
            surfaces.MouseDown(point);
            surface.Change();
        }

        public void MouseMove(PointF point)
        {
            surfaces.MouseMove(point);
        }

        public void MouseUp()
        {
            surfaces.MouseUp();
        }

        public void Wheel(PointF point, int clicks, bool withControl)
        {
        }

        public void KeyDown(Keys key)
        {
            switch (key)
            {
                case Keys.Escape:
                    close();
                    break;
                case Keys.Enter:
                    Finish();
                    break;
                default:
                    typing.Type(Typing.Letters(key));
                    surface.Change();
                    break;
            }
        }

        public void Closed()
        {
            editor.Cancel();
            surfaces.Dispose();
            backdrop.Dispose();
            preview.Dispose();
        }

        private void Finish()
        {
            editor.Save();
            close();
        }

        private void DrawPreview(
            Stage stage, RectangleF panel, float unit)
        {
            if (!editor.Colours.Equals(previewed))
            {
                previewed = editor.Colours;
                using Bitmap picture = logo.In(previewed);
                preview.Take(picture);
            }
            float size = PreviewUnits * unit;
            float bottom = panel.Bottom
                - ((PadUnits + RowUnits + GapUnits) * unit);
            stage.ShowSmall(preview, new RectangleF(
                panel.X + ((panel.Width - size) / 2),
                bottom - size, size, size), 0f);
        }

        private void Paint(Painter painter)
        {
            painter.Box(painter.Place,
                Color.Transparent, Theme.LineHover, RoundUnits);
            RectangleF inside = painter.Place;
            inside.Inflate(
                -painter.Units(PadUnits), -painter.Units(PadUnits));
            float step = painter.Units(StepUnits);
            RectangleF Next(float top, float height) =>
                new RectangleF(inside.X, top, inside.Width, height);

            RectangleF title = Next(inside.Y, painter.Units(TitleUnits));
            painter.Text("logo colours", title, Theme.Text,
                StringAlignment.Center, false, TitleSize);
            RectangleF tabs = Next(
                title.Bottom + step, painter.Units(RowUnits));
            PaintTabs(painter, tabs);
            RectangleF area = Next(tabs.Bottom + step, inside.Width);
            PaintArea(painter, area);
            RectangleF bar = Next(
                area.Bottom + step, painter.Units(BarUnits));
            PaintHues(painter, bar);
            PaintBoxes(painter, Next(bar.Bottom + step,
                painter.Units(LineUnits + RowUnits)));
            PaintButtons(painter, Next(
                inside.Bottom - painter.Units(RowUnits),
                painter.Units(RowUnits)));
        }

        private void PaintTabs(Painter painter, RectangleF row)
        {
            RectangleF[] places = Split(painter, row, 2);
            PaintTab(painter, places[0], "inside", LogoPart.Inside);
            PaintTab(painter, places[1], "letters", LogoPart.Letters);
        }

        private void PaintTab(Painter painter,
            RectangleF place, string name, LogoPart part)
        {
            painter.Pill(name, place, () => editor.Part = part,
                editor.Part == part ? PillKind.Picked : PillKind.Plain);
            float size = painter.Units(DotUnits);
            PointF middle = new PointF(place.X + size + painter.Units(2f),
                place.Y + (place.Height / 2));
            PaintDot(painter, middle, size + painter.Units(1f),
                Theme.LineHover);
            PaintDot(painter, middle, size, editor.Colours.Of(part));
        }

        // Stronger to the right and brighter to the top.
        private void PaintArea(Painter painter, RectangleF area)
        {
            PickedColour picked = editor.Picked;
            painter.Blend(area, AreaRoundUnits,
                LinearGradientMode.Horizontal,
                Color.White, picked.PureHue);
            painter.Blend(area, AreaRoundUnits,
                LinearGradientMode.Vertical,
                Color.FromArgb(0, Color.Black), Color.Black);
            painter.Box(area,
                Color.Transparent, Theme.LineHover, AreaRoundUnits);
            PaintKnob(painter, new PointF(
                area.X + (float)(picked.Strength * area.Width),
                area.Bottom - (float)(picked.Brightness * area.Height)),
                picked.Colour);
            PressAndDrag(painter, area, point => editor.Move(
                (point.X - area.X) / area.Width,
                (area.Bottom - point.Y) / area.Height));
        }

        private void PaintHues(Painter painter, RectangleF bar)
        {
            painter.Blend(
                bar, BarUnits, LinearGradientMode.Horizontal, Hues);
            double share = editor.Picked.Hue / PickedColour.FullTurn;
            PaintKnob(painter, new PointF(
                bar.X + (float)(share * bar.Width),
                bar.Y + (bar.Height / 2)), editor.Picked.PureHue);
            PressAndDrag(painter, bar, point => editor.Turn(
                (point.X - bar.X) / bar.Width * PickedColour.FullTurn));
        }

        private void PressAndDrag(
            Painter painter, RectangleF place, Action<PointF> pick)
        {
            Action<PointF> move = point =>
            {
                pick(point);
                surface.Change();
            };
            painter.Press(place, move, move);
        }

        private void PaintBoxes(Painter painter, RectangleF place)
        {
            RectangleF hex = place;
            hex.Width = painter.Units(HexUnits);
            RectangleF rest = RectangleF.FromLTRB(
                hex.Right + painter.Units(GapUnits),
                place.Y, place.Right, place.Bottom);
            RectangleF[] numbers = Split(painter, rest, 3);
            PaintBox(painter, hex, "hex", ColourBox.Hex);
            PaintBox(painter, numbers[0], "r", ColourBox.Red);
            PaintBox(painter, numbers[1], "g", ColourBox.Green);
            PaintBox(painter, numbers[2], "b", ColourBox.Blue);
        }

        private void PaintBox(Painter painter,
            RectangleF place, string name, ColourBox box)
        {
            RectangleF label = place;
            label.Height = painter.Units(LineUnits);
            painter.Text(name, label, Theme.Muted, StringAlignment.Center);
            RectangleF field = RectangleF.FromLTRB(
                place.X, label.Bottom, place.Right, place.Bottom);
            string text = typing.TextOf(box);
            if (typing.Open != box)
            {
                painter.Pill(text, field, () => typing.OpenBox(box));
                return;
            }
            if (typing.StartsOver)
            {
                painter.Box(field,
                    Theme.AccentGlass, Color.Transparent, RowUnits);
            }
            painter.Entry(text, field, typing.IsGood);
        }

        private void PaintButtons(Painter painter, RectangleF row)
        {
            RectangleF[] places = Split(painter, row, 3);
            painter.Pill("reset", places[0], editor.Reset);
            painter.Pill("cancel", places[1], close);
            painter.Pill("done", places[2], Finish, PillKind.Picked);
        }

        private static void PaintKnob(
            Painter painter, PointF middle, Color colour)
        {
            float size = painter.Units(KnobUnits);
            float ring = painter.Units(RingUnits);
            PaintDot(painter, middle, size + (ring / 2), Theme.Shade);
            PaintDot(painter, middle, size, Color.White);
            PaintDot(painter, middle, size - (ring * 2), colour);
        }

        private static void PaintDot(
            Painter painter, PointF middle, float size, Color colour)
        {
            painter.Dot(new RectangleF(middle.X - (size / 2),
                middle.Y - (size / 2), size, size), colour);
        }

        private static RectangleF[] Split(
            Painter painter, RectangleF row, int count)
        {
            float gap = painter.Units(GapUnits);
            float width = (row.Width - (gap * (count - 1))) / count;
            return Enumerable.Range(0, count)
                .Select(index => new RectangleF(
                    row.X + (index * (width + gap)),
                    row.Y, width, row.Height))
                .ToArray();
        }
    }
}
