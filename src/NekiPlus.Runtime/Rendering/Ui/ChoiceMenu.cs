using System;
using System.Collections.Generic;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class ChoiceMenu
    {
        private const float RowUnits = 17f;
        private const float PadUnits = 4f;
        private const float GapUnits = 3f;
        private const int MostRows = 12;
        private const int RowsPerClick = 3;

        private IReadOnlyList<(string Text, Action Pick)> rows =
            new (string, Action)[0];
        private int firstRow;

        public ChoiceMenu()
        {
            Surface = new Surface(Paint);
        }

        public Surface Surface { get; }

        public bool IsOpen => rows.Count > 0;

        private int ShownRows => Math.Min(rows.Count, MostRows);

        public void Open(RectangleF under, float unit, Size screen,
            IReadOnlyList<(string Text, Action Pick)> choices)
        {
            rows = choices;
            firstRow = 0;
            int height = (int)(((ShownRows * RowUnits)
                + (PadUnits * 2)) * unit);
            float below = under.Bottom + (GapUnits * unit);
            float above = under.Top - (GapUnits * unit) - height;
            Surface.Place = new Rectangle((int)under.X,
                (int)(below + height > screen.Height ? above : below),
                (int)under.Width, height);
            Surface.Change();
        }

        public void Close()
        {
            rows = new (string, Action)[0];
            Surface.Place = Rectangle.Empty;
        }

        public void Wheel(int clicks)
        {
            firstRow = ClipRange.Within(firstRow - (clicks * RowsPerClick),
                0, rows.Count - ShownRows);
            Surface.Change();
        }

        private void Paint(Painter painter)
        {
            painter.Box(painter.Place, Theme.Card, Theme.LineHover, 9f);
            RectangleF inside = painter.Place;
            inside.Inflate(
                -painter.Units(PadUnits), -painter.Units(PadUnits));
            float height = painter.Units(RowUnits);
            for (int index = 0; index < ShownRows; index++)
            {
                (string text, Action pick) = rows[firstRow + index];
                PaintRow(painter, text, pick, new RectangleF(inside.X,
                    inside.Y + (index * height), inside.Width, height));
            }
            if (rows.Count > ShownRows)
            {
                PaintPosition(painter, inside);
            }
        }

        private void PaintRow(Painter painter,
            string text, Action pick, RectangleF row)
        {
            bool isHot = painter.IsHot(row);
            if (isHot)
            {
                painter.Box(row, Theme.AccentGlass, Theme.AccentGlass, 6f);
            }
            RectangleF words = row;
            words.Inflate(-painter.Units(6f), 0);
            painter.Text(text, words,
                isHot ? Theme.AccentHover : Theme.SoftText);
            painter.Press(row, _ =>
            {
                Close();
                pick();
            });
        }

        private void PaintPosition(Painter painter, RectangleF inside)
        {
            float width = painter.Units(2f);
            float height = inside.Height * ShownRows / rows.Count;
            painter.Fill(new RectangleF(inside.Right - width,
                inside.Y + (inside.Height * firstRow / rows.Count),
                width, height), Theme.AccentLine);
        }
    }
}
