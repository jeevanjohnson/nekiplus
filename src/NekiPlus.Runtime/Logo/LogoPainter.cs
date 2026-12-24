using System;
using System.Drawing;

namespace NekiPlus.Runtime.Logo
{
    // The stored logo holds only greys: black inside, light letters and a
    // white frame. How light a pixel is says how much of the letters or the
    // frame covers the inside there, so edges stay smooth in any colour.
    public static class LogoPainter
    {
        public const int PixelBytes = 4;

        private const int Levels = byte.MaxValue + 1;
        private const int AlphaAt = 3;

        // This square holds all of the letters and none of the frame.
        private const double LettersFrom = 200.0 / 1080;
        private const double LettersTo = 880.0 / 1080;

        // Pixels are blue, green, red and alpha.
        public static void Paint(
            byte[] stored, byte[] painted, int size, LogoColours colours)
        {
            byte[] letters = Blend(colours.Inside, colours.Letters,
                LogoColours.Usual.Letters.R);
            byte[] frame = Blend(
                colours.Inside, Color.White, byte.MaxValue);
            int from = (int)(size * LettersFrom);
            int to = (int)(size * LettersTo);
            for (int row = 0; row < size; row++)
            {
                bool hasLetters = row >= from && row < to;
                int start = row * size * PixelBytes;
                for (int column = 0; column < size; column++)
                {
                    byte[] blend = hasLetters && column >= from
                        && column < to ? letters : frame;
                    int at = start + (column * PixelBytes);
                    int light = stored[at] * PixelBytes;
                    painted[at] = blend[light];
                    painted[at + 1] = blend[light + 1];
                    painted[at + 2] = blend[light + 2];
                    painted[at + AlphaAt] = stored[at + AlphaAt];
                }
            }
        }

        // The colour for every level of light, ready to look up.
        private static byte[] Blend(Color dark, Color light, int full)
        {
            byte[] blend = new byte[Levels * PixelBytes];
            for (int level = 0; level < Levels; level++)
            {
                double share = Math.Min(1, level / (double)full);
                int at = level * PixelBytes;
                blend[at] = Between(dark.B, light.B, share);
                blend[at + 1] = Between(dark.G, light.G, share);
                blend[at + 2] = Between(dark.R, light.R, share);
            }
            return blend;
        }

        private static byte Between(byte dark, byte light, double share)
        {
            return (byte)Math.Round(dark + ((light - dark) * share));
        }
    }
}
