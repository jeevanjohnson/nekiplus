using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Reflection;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // An item in neki's own options list, painted by nekiplus. neki
    // scrolls it, cuts it off at the edges and finds it when searching.
    public sealed class OptionCard
    {
        private const float WidthUnits = 244f;
        private const float ScreenUnits = 480f;
        private const float OnePixel = 1.6f;
        private const int OptionsLayer = 6;
        private const BindingFlags Any = BindingFlags.Instance
            | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly GameMembers members;
        private readonly Action<Painter> paint;
        private readonly Func<string> words;
        private readonly float height;
        private readonly List<HitArea> areas = new List<HitArea>();
        private readonly object sprite;
        private Size screen;
        private Size size;
        private float unit;
        private float pixelsPerUnit;
        private object picture;
        private string shown;
        private RectangleF? hot;
        private bool isUnderMouse;

        // The height is in the painter's units, the width in neki's.
        public OptionCard(GameMembers members, Size screen, float height,
            Action<Painter> paint, Func<string> words)
        {
            this.members = members;
            this.paint = paint;
            this.words = words;
            this.height = height;
            shown = words();
            Measure(screen);
            picture = NewPicture();
            sprite = MakeSprite();
            Item = MakeItem();
        }

        public object Item { get; }

        public void FindBy(string found)
        {
            ((IList)members.Field("optionsWords").GetValue(Item)!)
                .Add(found.ToLowerInvariant());
        }

        public void WhenClicked(Action press)
        {
            On(sprite, "whenClicked", press);
        }

        // A picture keeps the size it was made with, so a new screen size
        // needs a new one or neki stretches it.
        public void Fit(Size newScreen)
        {
            if (newScreen == screen)
            {
                return;
            }
            Measure(newScreen);
            hot = null;
            object old = picture;
            picture = NewPicture();
            sprite.GetType().GetMethod("SetTexture", Any)!
                .Invoke(sprite, new[] { picture });
            ((IDisposable)old).Dispose();
            SetScale(sprite);
            SetHeight(Item);
        }

        public void Update(PointF mouse)
        {
            RectangleF? next = isUnderMouse ? At(mouse)?.Place : null;
            string now = words();
            if (next == hot && now == shown)
            {
                return;
            }
            hot = next;
            shown = now;
            using Bitmap painted = Painted();
            members.Method("takePicture")
                .Invoke(picture, new object[] { painted });
        }

        public void Press(PointF mouse)
        {
            At(mouse)?.Press?.Invoke(Inside(mouse));
        }

        private HitArea? At(PointF mouse)
        {
            PointF point = Inside(mouse);
            return areas.LastOrDefault(area => area.Place.Contains(point));
        }

        // From a place on the screen to one in the painted picture.
        private PointF Inside(PointF mouse)
        {
            object box = members.Field("spriteBox").GetValue(sprite)!;
            float Edge(string name) => (float)box.GetType()
                .GetField(name)!.GetValue(box)!;
            float width = Edge("Width");
            float share = width > 0 ? size.Width / width : 0;
            return new PointF((mouse.X - Edge("X")) * share,
                (mouse.Y - Edge("Y")) * share);
        }

        private void Measure(Size newScreen)
        {
            screen = newScreen;
            // neki's list grows with the height of the screen only.
            unit = Painter.UnitForHeight(screen.Height);
            pixelsPerUnit = screen.Height / ScreenUnits;
            size = new Size(
                (int)Math.Ceiling(WidthUnits * pixelsPerUnit),
                (int)Math.Ceiling(height * unit));
        }

        private object NewPicture()
        {
            using Bitmap painted = Painted();
            return members.Method("pictureFrom")
                .Invoke(null, new object?[] { painted, null })!;
        }

        private Bitmap Painted()
        {
            Bitmap bitmap = new Bitmap(size.Width, size.Height);
            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            areas.Clear();
            paint(new Painter(graphics, new RectangleF(PointF.Empty, size),
                unit, areas, hot));
            return bitmap;
        }

        private object MakeItem()
        {
            object item =
                Activator.CreateInstance(members.Type("optionsItem"))!;
            object sprites =
                members.Field("optionsSprites").GetValue(item)!;
            members.Method("addSprite")
                .Invoke(sprites, new[] { sprite });
            SetHeight(item);
            return item;
        }

        private void SetHeight(object item)
        {
            members.Method("optionsSetSize").Invoke(item, new[]
            {
                Vector(WidthUnits, size.Height / pixelsPerUnit),
            });
        }

        private void SetScale(object made)
        {
            members.Field("spriteScale")
                .SetValue(made, OnePixel / pixelsPerUnit);
        }

        private object MakeSprite()
        {
            ConstructorInfo make = members.Constructor("sprite");
            ParameterInfo[] wanted = make.GetParameters();
            object made = make.Invoke(new[]
            {
                picture,
                Enum.ToObject(wanted[1].ParameterType, OptionsLayer),
                Enum.ToObject(wanted[2].ParameterType, 0),
                Enum.ToObject(wanted[3].ParameterType, 0),
                Vector(0f, 0f),
            });
            // neki drops a sprite that neither moves nor says it stays.
            members.Field("spriteStays").SetValue(made, true);
            SetScale(made);
            members.Field("textClickable").SetValue(made, true);
            // neki scrolls its list by dragging only when the press
            // itself is not used up by a click.
            members.Field("clicksOnRelease").SetValue(made, true);
            On(made, "whenEntered", () => isUnderMouse = true);
            On(made, "whenLeft", () => isUnderMouse = false);
            return made;
        }

        private object Vector(float x, float y)
        {
            return Activator.CreateInstance(
                members.Field("spriteStretch").FieldType, x, y)!;
        }

        private void On(object made, string moment, Action action)
        {
            EventHandler handler = (_, __) => action();
            members.Method(moment).Invoke(made, new object[] { handler });
        }
    }
}
