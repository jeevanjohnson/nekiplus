using System.Drawing;
using System.Globalization;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Logo
{
    // Typing in one of the boxes that show a colour as text.
    public sealed class ColourTyping
    {
        private const int LongestHex = 7;
        private const int LongestNumber = 3;
        private const char HexSign = '#';
        private const char Erase = '\b';

        private readonly LogoColourEditor editor;
        private TextEntry entry = new TextEntry(0, _ => false);

        public ColourTyping(LogoColourEditor editor)
        {
            this.editor = editor;
        }

        public ColourBox? Open { get; private set; }

        // The first letter typed replaces what a box held when it opened.
        public bool StartsOver { get; private set; }

        public bool IsGood { get; private set; } = true;

        public string TextOf(ColourBox box)
        {
            if (box == Open)
            {
                return entry.Text;
            }
            Color colour = editor.Picked.Colour;
            switch (box)
            {
                case ColourBox.Red: return Number(colour.R);
                case ColourBox.Green: return Number(colour.G);
                case ColourBox.Blue: return Number(colour.B);
                default: return ColourText.Of(colour);
            }
        }

        public void OpenBox(ColourBox box)
        {
            Close();
            string text = TextOf(box);
            entry = box == ColourBox.Hex
                ? new TextEntry(LongestHex, letter =>
                    letter == HexSign || ColourText.IsDigit(letter))
                : new TextEntry(LongestNumber, letter =>
                    letter >= '0' && letter <= '9');
            entry.Open(text);
            Open = box;
            StartsOver = true;
        }

        public void Close()
        {
            Open = null;
            StartsOver = false;
            IsGood = true;
        }

        public void Type(string letters)
        {
            if (Open == null || letters.Length == 0)
            {
                return;
            }
            bool isPasted = letters.Length > 1;
            if (isPasted || (StartsOver && letters[0] != Erase))
            {
                entry.Open(string.Empty);
            }
            StartsOver = false;
            entry.Type(letters);
            Color? typed = Read(Open.Value);
            IsGood = typed != null;
            if (typed is Color colour)
            {
                editor.Take(colour);
            }
        }

        private Color? Read(ColourBox box)
        {
            if (box == ColourBox.Hex)
            {
                return ColourText.Read(entry.Text);
            }
            if (!byte.TryParse(entry.Text, NumberStyles.None,
                CultureInfo.InvariantCulture, out byte number))
            {
                return null;
            }
            Color now = editor.Picked.Colour;
            switch (box)
            {
                case ColourBox.Red:
                    return Color.FromArgb(number, now.G, now.B);
                case ColourBox.Green:
                    return Color.FromArgb(now.R, number, now.B);
                default:
                    return Color.FromArgb(now.R, now.G, number);
            }
        }

        private static string Number(byte value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
