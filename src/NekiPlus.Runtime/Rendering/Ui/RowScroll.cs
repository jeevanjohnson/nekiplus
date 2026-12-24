using System;
using System.Collections.Generic;
using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Rows of one height that can be scrolled, with a thin line at the
    // right that shows where the list is.
    public sealed class RowScroll
    {
        private const float BarUnits = 1.5f;
        private const float BarGapUnits = 5f;

        private readonly float rowUnits;
        private readonly float gapUnits;
        private float scrollUnits;

        public RowScroll(float rowUnits, float gapUnits)
        {
            this.rowUnits = rowUnits;
            this.gapUnits = gapUnits;
        }

        public void Scroll(int rows)
        {
            scrollUnits += rows * (rowUnits + gapUnits);
        }

        public void ShowFirst()
        {
            scrollUnits = 0;
        }

        // Painting brings this back to the last row.
        public void ShowLast()
        {
            scrollUnits = float.MaxValue;
        }

        public void Paint<T>(Painter painter, RectangleF room,
            IReadOnlyList<T> items, Action<RectangleF, T> paint)
        {
            float step = painter.Units(rowUnits + gapUnits);
            float height = (items.Count * step) - painter.Units(gapUnits);
            float most = Math.Max(0, height - room.Height);
            scrollUnits = Math.Max(0,
                Math.Min(scrollUnits, most / painter.Units(1f)));
            float scroll = painter.Units(scrollUnits);
            painter.Within(room, () =>
            {
                for (int index = 0; index < items.Count; index++)
                {
                    RectangleF row = new RectangleF(room.X,
                        room.Y - scroll + (index * step),
                        room.Width, painter.Units(rowUnits));
                    if (row.IntersectsWith(room))
                    {
                        paint(row, items[index]);
                    }
                }
            });
            if (most > 0)
            {
                PaintPosition(painter, room, scroll, height);
            }
        }

        private static void PaintPosition(Painter painter,
            RectangleF room, float scroll, float height)
        {
            painter.Fill(new RectangleF(
                room.Right + painter.Units(BarGapUnits),
                room.Y + (room.Height * scroll / height),
                painter.Units(BarUnits),
                room.Height * room.Height / height), Theme.AccentLine);
        }
    }
}
