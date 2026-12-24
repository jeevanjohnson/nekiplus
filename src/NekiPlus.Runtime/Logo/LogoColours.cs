using System;
using System.Drawing;

namespace NekiPlus.Runtime.Logo
{
    public sealed class LogoColours : IEquatable<LogoColours>
    {
        public static readonly LogoColours Usual = new LogoColours(
            Color.FromArgb(0, 0, 0), Color.FromArgb(250, 250, 250));

        public LogoColours(Color inside, Color letters)
        {
            Inside = inside;
            Letters = letters;
        }

        public Color Inside { get; }

        public Color Letters { get; }

        // Saved text that is not a colour counts as the usual colour.
        public static LogoColours Read(string inside, string letters)
        {
            return new LogoColours(
                ColourText.Read(inside) ?? Usual.Inside,
                ColourText.Read(letters) ?? Usual.Letters);
        }

        public Color Of(LogoPart part)
        {
            return part == LogoPart.Inside ? Inside : Letters;
        }

        public bool Equals(LogoColours? other)
        {
            return other != null
                && Inside.ToArgb() == other.Inside.ToArgb()
                && Letters.ToArgb() == other.Letters.ToArgb();
        }

        public override bool Equals(object? other)
        {
            return Equals(other as LogoColours);
        }

        public override int GetHashCode()
        {
            return (Inside.ToArgb() * 397) ^ Letters.ToArgb();
        }
    }
}
