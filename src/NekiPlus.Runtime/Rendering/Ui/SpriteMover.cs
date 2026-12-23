using System;
using System.Collections;
using System.Drawing;
using System.Reflection;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class SpriteMover
    {
        private const string PlaceMove = "Movement";

        // neki's numbers for where a sprite's place is measured from.
        private const int ScreenPixels = 5;
        private const int TopLeft = 6;

        private readonly FieldInfo place;
        private readonly FieldInfo start;
        private readonly FieldInfo anchor;
        private readonly FieldInfo stretch;
        private readonly FieldInfo textBox;
        private readonly FieldInfo textChanged;
        private readonly FieldInfo moves;
        private readonly FieldInfo moveKind;
        private readonly FieldInfo moveFrom;
        private readonly FieldInfo moveTo;

        public SpriteMover(GameMembers members)
        {
            place = members.Field("spritePlace");
            start = members.Field("spriteStart");
            anchor = members.Field("spriteAnchor");
            stretch = members.Field("spriteStretch");
            textBox = members.Field("textBox");
            textChanged = members.Field("textChanged");
            moves = members.Field("spriteMoves");
            moveKind = members.Field("moveKind");
            moveFrom = members.Field("moveFrom");
            moveTo = members.Field("moveTo");
        }

        public void Move(object sprite, float right)
        {
            if (AnchorOf(sprite) != TopLeft)
            {
                return;
            }
            if (IsAtLeftEdge(sprite))
            {
                Widen(sprite, right * 2f);
                return;
            }
            Sideways.AddTo(place, sprite, right);
            Sideways.AddTo(start, sprite, right);
            foreach (object move in (IEnumerable)moves.GetValue(sprite)!)
            {
                if (moveKind.GetValue(move)!.ToString() == PlaceMove)
                {
                    Sideways.AddTo(moveFrom, move, right);
                    Sideways.AddTo(moveTo, move, right);
                }
            }
        }

        // A sprite as big as the old screen has to cover the new one.
        public void Cover(object sprite, Size from, Size to)
        {
            if (AnchorOf(sprite) == ScreenPixels
                && stretch.GetValue(sprite)!.Equals(Vector(from)))
            {
                stretch.SetValue(sprite, Vector(to));
            }
        }

        // The title and the back button keep to the edge on any screen.
        private bool IsAtLeftEdge(object sprite)
        {
            const float titleLeft = 2f;
            return Sideways.Of(place, sprite) <= titleLeft;
        }

        private void Widen(object sprite, float added)
        {
            if (textBox.DeclaringType!.IsInstanceOfType(sprite)
                && Sideways.Of(textBox, sprite) > 0f)
            {
                Sideways.AddTo(textBox, sprite, added);
                textChanged.SetValue(sprite, true);
            }
        }

        private int AnchorOf(object sprite)
        {
            const int notASprite = -1;
            return anchor.DeclaringType!.IsInstanceOfType(sprite)
                ? Convert.ToInt32(anchor.GetValue(sprite)) : notASprite;
        }

        private object Vector(Size size)
        {
            return Activator.CreateInstance(stretch.FieldType,
                (float)size.Width, (float)size.Height)!;
        }
    }
}
