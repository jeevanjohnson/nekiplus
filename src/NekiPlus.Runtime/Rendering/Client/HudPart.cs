namespace NekiPlus.Runtime.Rendering.Client
{
    // "Anchor", "X" and "Y" are where neki puts a part nobody has moved.
    public sealed class HudPart
    {
        public HudPart(string key, string name,
            string anchor, string x, string y,
            bool isOwn = false)
        {
            Key = key;
            Name = name;
            Anchor = anchor;
            X = x;
            Y = y;
            IsOwn = isOwn;
        }

        public string Key { get; }

        public string Name { get; }

        public string Anchor { get; }

        public string X { get; }

        public string Y { get; }

        // Made by the player: there is nothing to show without them.
        public bool IsOwn { get; }
    }
}
