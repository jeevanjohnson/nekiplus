using System;

namespace NekiPlus.Runtime.Rendering.Client
{
    // A line the player is typing.
    public sealed class TextEntry
    {
        private const char Erase = '\b';

        private readonly int longest;
        private readonly Func<char, bool> isWanted;

        public TextEntry(int longest, Func<char, bool> isWanted)
        {
            this.longest = longest;
            this.isWanted = isWanted;
        }

        public string Text { get; private set; } = string.Empty;

        public bool IsOpen { get; private set; }

        public void Open(string text)
        {
            Text = text;
            IsOpen = true;
        }

        public void Close()
        {
            IsOpen = false;
        }

        public void Type(string letters)
        {
            foreach (char letter in letters)
            {
                if (letter == Erase)
                {
                    Text = Text.Substring(0, Math.Max(0, Text.Length - 1));
                }
                else if (Text.Length < longest && isWanted(letter))
                {
                    Text += letter;
                }
            }
        }
    }
}
