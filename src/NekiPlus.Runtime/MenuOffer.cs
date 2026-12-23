using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    // What one menu offers, in order, and the value that is selected.
    public sealed class MenuOffer
    {
        private readonly IReadOnlyList<MenuItem> items;

        internal MenuOffer(IReadOnlyList<MenuItem> items, int selected)
        {
            this.items = items;
            Selected = selected;
        }

        public int Count => items.Count;
        public int Selected { get; }

        public string Label(int place)
        {
            return items[place].Label;
        }

        public int Value(int place)
        {
            return items[place].Value;
        }
    }

    internal sealed class MenuItem
    {
        public MenuItem(string label, int value)
        {
            Label = label;
            Value = value;
        }

        public string Label { get; }
        public int Value { get; }
    }
}
