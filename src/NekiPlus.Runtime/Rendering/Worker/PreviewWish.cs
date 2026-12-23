using System.Collections.Generic;

namespace NekiPlus.Runtime.Rendering
{
    public sealed class PreviewWish
    {
        public bool Paused { get; set; }

        public int? SeekMs { get; set; }

        public Dictionary<string, int> Settings { get; } =
            new Dictionary<string, int>();
    }
}
