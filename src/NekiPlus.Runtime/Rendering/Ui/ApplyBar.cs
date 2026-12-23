using System;
using System.Drawing;
using System.Linq;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A pill on the preview that fills while a change loads.
    public sealed class ApplyBar : IDisposable
    {
        private const float HeightUnits = 20f;
        private const float PadUnits = 12f;
        private const float EdgeUnits = 8f;

        private readonly PreviewPlayer player;
        private readonly Surface surface;
        private string shown = string.Empty;
        private float textUnits;

        public ApplyBar(PreviewPlayer player)
        {
            this.player = player;
            surface = new Surface(painter => painter.Text(shown,
                painter.Place, Theme.Text, StringAlignment.Center));
        }

        public void Draw(Stage stage, RectangleF picture, float unit)
        {
            string text = SlowWords.Of(player);
            if (text != shown)
            {
                shown = text;
                textUnits = Surface.WidthOf(text);
                surface.Change();
            }
            if (text.Length == 0)
            {
                return;
            }
            Place(picture, unit);
            RectangleF pill = surface.Place;
            stage.Fill(pill, Theme.Card, pill.Height / 2);
            stage.Progress(pill,
                player.Applying.Any() ? player.ApplyShare : 1, unit);
            surface.Draw(stage, unit);
        }

        public void Dispose()
        {
            surface.Dispose();
        }

        private void Place(RectangleF picture, float unit)
        {
            float edge = EdgeUnits * unit;
            float height = HeightUnits * unit;
            surface.Place = Rectangle.Round(new RectangleF(
                picture.X + edge, picture.Bottom - edge - height,
                (textUnits + (PadUnits * 2)) * unit, height));
        }
    }
}
