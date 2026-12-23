namespace NekiPlus.Runtime.Rendering.Client
{
    public sealed class BoardPick
    {
        public BoardScope Scope { get; set; }

        public bool ByPp { get; set; }

        // Only scores with the replay's own mods.
        public bool SameMods { get; set; }

        public bool IsOnline => Scope != BoardScope.Local;

        public BoardPick Copy()
        {
            return (BoardPick)MemberwiseClone();
        }

        public bool IsSameAs(BoardPick other)
        {
            return Scope == other.Scope && ByPp == other.ByPp
                && SameMods == other.SameMods;
        }
    }
}
