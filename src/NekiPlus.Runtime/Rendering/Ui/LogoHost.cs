using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using NekiPlus.Runtime.Logo;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // neki draws all its logos from one loaded picture. This paints that
    // picture when neki loads it, and again while colours are picked.
    public static class LogoHost
    {
        public const string PictureName = "menu-neki";

        private const string BigPictureName = PictureName + "@2x";

        private static LogoColours? picked;
        private static LogoColours? painted;

        // As neki last loaded it, so in the size neki uses now.
        public static LogoPicture? Stored { get; private set; }

        public static Bitmap? Paint(Bitmap? picture, string name)
        {
            bool isLogo = name == PictureName || name == BigPictureName;
            return picture == null || !isLogo
                ? picture : PaintLogo(picture);
        }

        public static void Show(LogoColours colours)
        {
            picked = colours;
        }

        // Once a frame at most, however often the colours change.
        public static void Update(GameControls game)
        {
            if (picked == null || Stored == null || picked.Equals(painted))
            {
                return;
            }
            painted = picked;
            using Bitmap picture = Stored.In(picked);
            game.ReplacePicture(PictureName, picture);
        }

        // Without the logo's colours neki must still start.
        private static Bitmap PaintLogo(Bitmap picture)
        {
            try
            {
                LogoPicture stored = new LogoPicture(picture);
                LogoColours colours = picked ?? Saved();
                Bitmap ours = stored.In(colours);
                Stored = stored;
                painted = colours;
                picture.Dispose();
                return ours;
            }
            catch (Exception)
            {
                return picture;
            }
        }

        private static LogoColours Saved()
        {
            GameMembers members =
                GameMembers.Load(Assembly.GetEntryAssembly()!);
            return new LiveSettings((IDictionary<string, object>)
                members.Field("settings").GetValue(null)!).Logo;
        }
    }
}
