using System;
using System.Drawing;

namespace NekiPlus.Runtime.Logo
{
    // One colour as a place in a colour picker. Grey has no hue and black
    // has no strength either, so those keep what was picked before.
    public sealed class PickedColour
    {
        public const double FullTurn = 360;

        private const double Sixth = FullTurn / 6;
        private const double Most = byte.MaxValue;

        public PickedColour(Color colour)
        {
            Take(colour);
        }

        public Color Colour { get; private set; }

        public double Hue { get; private set; }

        public double Strength { get; private set; }

        public double Brightness { get; private set; }

        public Color PureHue => Mix(Hue, 1, 1);

        public void Take(Color colour)
        {
            Colour = colour;
            double red = colour.R / Most;
            double green = colour.G / Most;
            double blue = colour.B / Most;
            double top = Math.Max(red, Math.Max(green, blue));
            double spread = top - Math.Min(red, Math.Min(green, blue));
            Brightness = top;
            if (top > 0)
            {
                Strength = spread / top;
            }
            if (spread > 0)
            {
                Hue = HueOf(red, green, blue, top, spread);
            }
        }

        public void Move(double strength, double brightness)
        {
            Strength = Share(strength);
            Brightness = Share(brightness);
            Colour = Mix(Hue, Strength, Brightness);
        }

        public void Turn(double hue)
        {
            Hue = Math.Max(0, Math.Min(FullTurn, hue));
            Colour = Mix(Hue, Strength, Brightness);
        }

        private static double HueOf(double red, double green, double blue,
            double top, double spread)
        {
            double sixths = (top - red) < double.Epsilon
                ? (green - blue) / spread
                : (top - green) < double.Epsilon
                    ? 2 + ((blue - red) / spread)
                    : 4 + ((red - green) / spread);
            return ((sixths * Sixth) + FullTurn) % FullTurn;
        }

        private static Color Mix(
            double hue, double strength, double brightness)
        {
            int Part(int start)
            {
                double at = (start + (hue / Sixth)) % 6;
                double taken = Math.Max(
                    0, Math.Min(1, Math.Min(at, 4 - at)));
                return (int)Math.Round(
                    Most * brightness * (1 - (strength * taken)));
            }
            const int redStart = 5;
            const int greenStart = 3;
            const int blueStart = 1;
            return Color.FromArgb(
                Part(redStart), Part(greenStart), Part(blueStart));
        }

        private static double Share(double value)
        {
            return Math.Max(0, Math.Min(1, value));
        }
    }
}
