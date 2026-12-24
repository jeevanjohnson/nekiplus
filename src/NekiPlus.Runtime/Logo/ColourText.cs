using System;
using System.Drawing;
using System.Globalization;
using System.Linq;

namespace NekiPlus.Runtime.Logo
{
    // Colours as people write them, such as #1B2A6B.
    public static class ColourText
    {
        private const int ShortLength = 3;
        private const int FullLength = 6;

        public static string Of(Color colour)
        {
            return "#" + colour.R.ToString("X2", CultureInfo.InvariantCulture)
                + colour.G.ToString("X2", CultureInfo.InvariantCulture)
                + colour.B.ToString("X2", CultureInfo.InvariantCulture);
        }

        public static Color? Read(string text)
        {
            string digits = text.Trim();
            if (digits.StartsWith("#", StringComparison.Ordinal))
            {
                digits = digits.Substring(1);
            }
            if (digits.Length == ShortLength)
            {
                digits = string.Concat(
                    digits.Select(digit => new string(digit, 2)));
            }
            if (digits.Length != FullLength || !digits.All(IsDigit))
            {
                return null;
            }
            return Color.FromArgb(
                Pair(digits, 0), Pair(digits, 2), Pair(digits, 4));
        }

        public static bool IsDigit(char letter)
        {
            return (letter >= '0' && letter <= '9')
                || (letter >= 'a' && letter <= 'f')
                || (letter >= 'A' && letter <= 'F');
        }

        private static int Pair(string digits, int start)
        {
            return int.Parse(digits.Substring(start, 2),
                NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
    }
}
