using System;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A small pill in a row of pills.
    public sealed class Chip
    {
        public Chip(string text, PillKind kind, Action press)
        {
            Text = text;
            Kind = kind;
            Press = press;
        }

        public string Text { get; }

        public PillKind Kind { get; }

        public Action Press { get; }

        public static Chip Switch(string text, bool isOn,
            Action<bool> change)
        {
            return new Chip(text,
                isOn ? PillKind.Picked : PillKind.Plain,
                () => change(!isOn));
        }
    }
}
