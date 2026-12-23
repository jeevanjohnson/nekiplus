using System;
using System.Drawing;
using System.Globalization;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Whose play this is, next to the way out.
    public sealed class TitleLine
    {
        public const float HeightUnits = 16f;

        private const float GapUnits = 7f;
        private const float TitleSize = 12f;
        private const float MostTitleShare = 0.6f;

        private readonly ScoreMap score;
        private readonly Action back;

        public TitleLine(ScoreMap score, Action back)
        {
            this.score = score;
            this.back = back;
            Surface = new Surface(Paint);
        }

        public Surface Surface { get; }

        private void Paint(Painter painter)
        {
            RectangleF place = painter.Place;
            float gap = painter.Units(GapUnits);
            painter.Pill("‹", new RectangleF(
                place.X, place.Y, place.Height, place.Height), back);
            place = RectangleF.FromLTRB(place.X + place.Height + gap,
                place.Y, place.Right, place.Bottom);
            string title = score.Map.Title;
            RectangleF name = place;
            name.Width = Math.Min(place.Width * MostTitleShare,
                painter.WidthOf(title, true, TitleSize)
                    + painter.Units(2f));
            painter.Text(title, name, Theme.Text,
                StringAlignment.Near, true, TitleSize);
            string accuracy = score.Replay.Accuracy.ToString(
                "0.00%", CultureInfo.InvariantCulture);
            painter.Text(score.Play + " · " + accuracy,
                RectangleF.FromLTRB(name.Right + gap, place.Y,
                    place.Right, place.Bottom), Theme.Muted);
        }
    }
}
