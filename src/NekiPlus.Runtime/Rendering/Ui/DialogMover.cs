using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Keeps an open dialog in the middle when the screen changes shape.
    // Everything moves by the same amount, so what neki adds later
    // lands in the right place too.
    public sealed class DialogMover
    {
        private const BindingFlags Own = BindingFlags.Instance
            | BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.DeclaredOnly;

        private readonly GameMembers members;
        private readonly FieldInfo layer;
        private readonly FieldInfo hasArea;
        private readonly FieldInfo centres;
        private readonly SpriteMover sprites;

        public DialogMover(GameMembers members)
        {
            this.members = members;
            layer = members.Field("dialogLayer");
            hasArea = members.Field("layerHasArea");
            centres = members.Field("layerCentres");
            sprites = new SpriteMover(members);
        }

        public void Fit(object dialog, Size from, Size to)
        {
            float right = (WidthUnits(to) - WidthUnits(from)) / 2f;
            foreach (object own in LayersOf(dialog).Where(IsFree))
            {
                foreach (object sprite in SpritesOf(own))
                {
                    sprites.Move(sprite, right);
                    sprites.Cover(sprite, from, to);
                }
            }
        }

        // neki measures every screen as 480 units high.
        private static float WidthUnits(Size size)
        {
            const float heightUnits = 480f;
            return size.Width * heightUnits / size.Height;
        }

        private IEnumerable<object> LayersOf(object dialog)
        {
            return OwnFields(dialog)
                .Where(field => field.FieldType == layer.FieldType)
                .Select(field => field.GetValue(dialog))
                .Concat(new[] { layer.GetValue(dialog) })
                .OfType<object>();
        }

        private bool IsFree(object own)
        {
            return !(bool)hasArea.GetValue(own)!
                && !(bool)centres.GetValue(own)!;
        }

        private object[] SpritesOf(object own)
        {
            return ((IEnumerable)members.Method("layerSprites")
                .Invoke(own, null)!).Cast<object>().ToArray();
        }

        // What a dialog adds to the kind every dialog is built on.
        private IEnumerable<FieldInfo> OwnFields(object dialog)
        {
            Type type = dialog.GetType();
            while (type != layer.DeclaringType)
            {
                foreach (FieldInfo field in type.GetFields(Own))
                {
                    yield return field;
                }
                type = type.BaseType!;
            }
        }
    }
}
