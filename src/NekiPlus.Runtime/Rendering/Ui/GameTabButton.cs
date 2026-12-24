using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Reflection;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A tab that grows out of the screen's bottom, like neki's own "Online
    // Ranking", in the launcher's colours. It is one of neki's sprites, so
    // neki covers and removes it with everything else on its layer.
    public sealed class GameTabButton
    {
        private const float ScreenUnits = 480f;
        private const float PicturePixels = 768f;
        private const float Depth = 0.95f;
        private const float RoundUnits = 4f;
        private const float TextUnits = 14f;
        private const int TopRight = 8;
        private const BindingFlags Any = BindingFlags.Instance
            | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly GameMembers members;
        private readonly string words;
        private readonly Size screen;
        private readonly Size size;
        private readonly MethodInfo takePicture;
        private readonly object picture;

        // The place is in neki's units. It counts from the screen's right
        // side to the button's left side, and ends at the screen's bottom.
        public GameTabButton(GameMembers members, object layer,
            string words, RectangleF place, Size screen, Action press)
        {
            this.members = members;
            this.words = words;
            this.screen = screen;
            float pixels = screen.Height / ScreenUnits;
            size = Size.Round(new SizeF(
                place.Width * pixels, place.Height * pixels));
            takePicture = TakePicture(members.Field("whitePixel").FieldType);
            picture = NewPicture();
            Show(isHot: false);
            object sprite = Sprite(place.Location);
            On(sprite, "whenEntered", () => Show(isHot: true));
            On(sprite, "whenLeft", () => Show(isHot: false));
            On(sprite, "whenClicked", press);
            members.Method("addSprite").Invoke(layer, new[] { sprite });
        }

        private Bitmap Paint(bool isHot)
        {
            RectangleF place = new RectangleF(PointF.Empty, size);
            Bitmap bitmap = new Bitmap(
                size.Width, size.Height, PixelFormat.Format32bppArgb);
            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            Painter painter = new Painter(
                graphics, place, Painter.UnitFor(screen),
                new List<HitArea>(), null);
            RectangleF tab = place;
            // The bottom line and corners stay below the screen.
            tab.Height += painter.Units(RoundUnits * 2);
            painter.Blend(tab, RoundUnits, LinearGradientMode.Vertical,
                isHot ? Theme.TabTopHover : Theme.TabTop, Theme.TabBottom);
            painter.Box(tab, Color.Transparent,
                isHot ? Theme.AccentLineHover : Theme.AccentLine,
                RoundUnits);
            painter.Text(words, place, Theme.Text,
                StringAlignment.Center, true, TextUnits);
            return bitmap;
        }

        private void Show(bool isHot)
        {
            using Bitmap bitmap = Paint(isHot);
            takePicture.Invoke(picture, new object[] { bitmap });
        }

        // The only thing neki's pictures do with a bitmap is copy it.
        private static MethodInfo TakePicture(Type kind)
        {
            return kind.GetMethods(Any).Single(method =>
                method.ReturnType == typeof(void)
                && method.GetParameters().Select(one => one.ParameterType)
                    .SequenceEqual(new[] { typeof(Bitmap) }));
        }

        private object NewPicture()
        {
            return takePicture.DeclaringType!.GetConstructor(Any, null,
                    new[] { typeof(int), typeof(int) }, null)!
                .Invoke(new object[] { size.Width, size.Height });
        }

        private object Sprite(PointF place)
        {
            const int allParameters = 9;
            ConstructorInfo make = members.Constructor("sprite")
                .DeclaringType!.GetConstructors(Any)
                .Single(one => one.GetParameters().Length == allParameters);
            Type[] kinds = make.GetParameters()
                .Select(parameter => parameter.ParameterType).ToArray();
            object sprite = make.Invoke(new[]
            {
                picture,
                Enum.ToObject(kinds[1], TopRight),
                Enum.ToObject(kinds[2], 0),
                Enum.ToObject(kinds[3], 0),
                Activator.CreateInstance(kinds[4], place.X, place.Y),
                Depth, true,
                Activator.CreateInstance(kinds[7],
                    byte.MaxValue, byte.MaxValue, byte.MaxValue,
                    byte.MaxValue),
                null,
            });
            // neki draws pictures as if every screen was 768 pixels high.
            members.Field("spriteScale").SetValue(
                sprite, PicturePixels / screen.Height);
            members.Field("textClickable").SetValue(sprite, true);
            return sprite;
        }

        private void On(object sprite, string moment, Action action)
        {
            EventHandler handler = (_, __) => action();
            members.Method(moment)
                .Invoke(sprite, new object[] { handler });
        }
    }
}
