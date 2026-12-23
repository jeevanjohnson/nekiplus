using System;
using System.Drawing;
using System.Reflection;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // A box made of one of neki's own texts, like its menus. neki draws, covers and
    // removes it together with everything else on its layer.
    public sealed class GameTextButton
    {
        private const float TextSize = 11f;
        private const float RoundCorner = 5f;
        private const float SpaceAbove = 4f;
        private const float Depth = 0.98f;
        private const int Centred = 2;

        private readonly GameMembers members;
        private readonly object text;

        public GameTextButton(GameMembers members, object layer,
            string words, RectangleF place, Action press)
        {
            this.members = members;
            text = Make(words, place);
            Colour("textInk", Theme.AccentHover);
            Show(isHot: false);
            On("whenEntered", () => Show(isHot: true));
            On("whenLeft", () => Show(isHot: false));
            On("whenClicked", press);
            members.Method("addSprite").Invoke(layer, new[] { text });
        }

        public void Say(string words)
        {
            members.Method("setText").Invoke(text, new object[] { words });
        }

        private object Make(string words, RectangleF place)
        {
            ConstructorInfo make = members.Constructor("newText");
            Type vector = make.GetParameters()[2].ParameterType;
            object made = make.Invoke(new[]
            {
                words, TextSize,
                Activator.CreateInstance(vector, place.X, place.Y),
                Activator.CreateInstance(vector, place.Width, place.Height),
                Depth, true, ColourOf(Color.White), false,
            });
            FieldInfo corners = members.Field("textCorners");
            corners.SetValue(made, Activator.CreateInstance(
                corners.FieldType, RoundCorner, RoundCorner,
                RoundCorner, RoundCorner));
            FieldInfo alignment = members.Field("textAlignment");
            alignment.SetValue(made,
                Enum.ToObject(alignment.FieldType, Centred));
            members.Field("textPadding").SetValue(made,
                Activator.CreateInstance(vector, 0f, SpaceAbove));
            members.Field("textClickable").SetValue(made, true);
            return made;
        }

        private void Show(bool isHot)
        {
            Colour("textFill", isHot ? Theme.AccentGlassHover : Theme.Card);
            Colour("textEdge", isHot
                ? Theme.AccentLineHover : Theme.AccentLine);
        }

        private void On(string moment, Action action)
        {
            EventHandler handler = (_, __) => action();
            members.Method(moment).Invoke(text, new object[] { handler });
        }

        private void Colour(string part, Color colour)
        {
            members.Method(part).Invoke(text, new[] { ColourOf(colour) });
        }

        private object ColourOf(Color colour)
        {
            return Activator.CreateInstance(members.Type("colour"),
                colour.R, colour.G, colour.B, colour.A);
        }
    }
}
