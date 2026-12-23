using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Stacks the rows of the side panel from top to bottom.
    public sealed class PanelRows
    {
        public const float RowUnits = 21f;

        private const float LabelUnits = 15f;
        private const float GapUnits = 4.5f;
        private const float ControlUnits = 150f;
        private const float ValueUnits = 34f;

        private readonly Action<RectangleF,
            IReadOnlyList<(string, Action)>> openMenu;
        private readonly RectangleF place;

        public PanelRows(Painter painter, RectangleF place,
            Action<RectangleF, IReadOnlyList<(string, Action)>> openMenu)
        {
            Painter = painter;
            this.place = place;
            this.openMenu = openMenu;
            Bottom = place.Top;
        }

        public Painter Painter { get; }

        public float Bottom { get; private set; }

        public RectangleF Next(float units = RowUnits)
        {
            RectangleF row = new RectangleF(
                place.X, Bottom, place.Width, Painter.Units(units));
            Bottom = row.Bottom;
            return row;
        }

        public void Gap(float units = GapUnits)
        {
            Next(units);
        }

        public void Label(string text)
        {
            Gap();
            Painter.Text(text, Next(LabelUnits), Theme.Muted);
        }

        public void Note(string text)
        {
            float height = Painter.ParagraphHeight(text, place.Width);
            Painter.Paragraph(
                text, Next(height / Painter.Units(1f)), Theme.Muted);
        }

        public void Pick(string name, string value,
            IEnumerable<(string, Action)> choices)
        {
            RectangleF box = Control(name);
            Painter.Choice(value, box,
                () => openMenu(box, choices.ToList()));
        }

        public void Slide(string name, double share, string value,
            Action<double> change)
        {
            RectangleF box = Control(name);
            Painter.Text(value, box, Theme.Muted, StringAlignment.Far);
            RectangleF line = box;
            line.Width -= Painter.Units(ValueUnits);
            Painter.Slider(line, share, change);
        }

        public void Entry(string name, string text, bool isGood)
        {
            Painter.Entry(text, Control(name), isGood);
        }

        public void Segments(IReadOnlyList<string> names,
            int picked, Action<int> pick)
        {
            RectangleF box = Next(RowUnits);
            Painter.Segments(box, names, picked, pick);
        }

        public void Chips(IEnumerable<Chip> chips)
        {
            float gap = Painter.Units(GapUnits);
            float height = Painter.Units(Painter.PillUnits);
            float left = place.X;
            RectangleF row = Next(Painter.PillUnits);
            foreach (Chip chip in chips)
            {
                float width = Painter.PillWidth(chip.Text);
                if (left + width > place.Right && left > place.X)
                {
                    Gap();
                    row = Next(Painter.PillUnits);
                    left = place.X;
                }
                RectangleF box = new RectangleF(
                    left, row.Y, width, height);
                Painter.Pill(chip.Text, box, chip.Press, chip.Kind);
                left = box.Right + gap;
            }
        }

        private RectangleF Control(string name)
        {
            RectangleF row = Next();
            Painter.Text(name, row, Theme.SoftText);
            float width = Painter.Units(ControlUnits);
            RectangleF box = new RectangleF(
                row.Right - width, row.Y, width, row.Height);
            box.Inflate(0, -Painter.Units(1.5f));
            return box;
        }
    }
}
