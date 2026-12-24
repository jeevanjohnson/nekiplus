using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Turns the icon of the last tab in neki's options into the "n+" logo.
    // It stays neki's own text, so neki still dims it and lights it up. Only
    // its picture is ours, because in a font the "+" sits higher than the "n".
    public sealed class TabIcon
    {
        private const string AnyText = "n";
        private const BindingFlags Any = BindingFlags.Instance
            | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly GameMembers members;
        private readonly object icon;
        private object? painted;

        public TabIcon(GameMembers members, object options)
        {
            this.members = members;
            icon = Find(members, options);
            members.Method("setText")
                .Invoke(icon, new object[] { AnyText });
        }

        // neki makes a new picture of its text for every screen size.
        public void Update()
        {
            object? picture = icon.GetType().GetMethod("GetTexture", Any)!
                .Invoke(icon, null);
            if (picture == null || ReferenceEquals(picture, painted))
            {
                return;
            }
            int Side(string name) =>
                (int)members.Method(name).Invoke(picture, null)!;
            using Bitmap logo =
                Logo(Side("pictureWidth"), Side("pictureHeight"));
            members.Method("takePicture")
                .Invoke(picture, new object[] { logo });
            painted = picture;
        }

        // Measured in shares of a square in the middle. Both letters are centred on 0.5.
        private static Bitmap Logo(int width, int height)
        {
            const float line = 0.08f;
            const float edge = 0.05f;
            const float corner = 0.24f;
            const float top = 0.36f;
            const float bottom = 0.64f;
            const float nLeft = 0.2f;
            const float nRight = 0.42f;
            const float plusLeft = 0.54f;
            const float plusRight = 0.8f;
            const float plusMiddle = (plusLeft + plusRight) / 2;
            const float plusArm = (plusRight - plusLeft) / 2;
            const float bow = nRight - nLeft;

            Bitmap bitmap = new Bitmap(width, height);
            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            int side = Math.Min(width, height);
            graphics.TranslateTransform(
                (width - side) / 2, (height - side) / 2);
            graphics.ScaleTransform(side, side);
            using GraphicsPath box = Rounded(edge / 2, corner);
            using SolidBrush inside = new SolidBrush(Theme.Card);
            using Pen frame = new Pen(Color.White, edge);
            graphics.FillPath(inside, box);
            graphics.DrawPath(frame, box);

            using Pen pen = new Pen(Color.White, line)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
            };
            using GraphicsPath n = new GraphicsPath();
            n.AddLine(nLeft, bottom, nLeft, top + (bow / 2));
            n.AddArc(nLeft, top, bow, bow, 180, 180);
            n.AddLine(nRight, top + (bow / 2), nRight, bottom);
            graphics.DrawPath(pen, n);
            graphics.DrawLine(pen, nLeft, top, nLeft, bottom);
            graphics.DrawLine(pen, plusLeft, 0.5f, plusRight, 0.5f);
            graphics.DrawLine(pen, plusMiddle, 0.5f - plusArm,
                plusMiddle, 0.5f + plusArm);
            return bitmap;
        }

        private static GraphicsPath Rounded(float inset, float corner)
        {
            float far = 1 - inset - (corner * 2);
            float size = corner * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(inset, inset, size, size, 180, 90);
            path.AddArc(far, inset, size, size, 270, 90);
            path.AddArc(far, far, size, size, 0, 90);
            path.AddArc(inset, far, size, size, 90, 90);
            path.CloseFigure();
            return path;
        }

        // The icon is the only text on a tab's button with a type of its own.
        private static object Find(GameMembers members, object options)
        {
            Type tab = members.Type("optionsTab");
            Type text = members.Method("setText").DeclaringType!;
            IList buttons = options.GetType().GetFields(Any)
                .Where(field => HoldsButtons(field.FieldType, tab))
                .Select(field => (IList)field.GetValue(options)!)
                .Single();
            object last = buttons[buttons.Count - 1]!;
            return last.GetType().GetFields(Any)
                .Select(field => field.GetValue(last))
                .Single(value => value != null
                    && value.GetType().BaseType == text)!;
        }

        private static bool HoldsButtons(Type list, Type tab)
        {
            return list.IsGenericType
                && typeof(IList).IsAssignableFrom(list)
                && list.GetGenericArguments()[0].GetFields(Any)
                    .Any(field => field.FieldType == tab);
        }
    }
}
