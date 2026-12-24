using System;
using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Players' osu! pictures.
    public sealed class ProfilePictures : SmallPictures<long>
    {
        private const int Side = 72;

        public ProfilePictures(Func<long, byte[]> download)
            : base(download, new Size(Side, Side))
        {
        }
    }
}
