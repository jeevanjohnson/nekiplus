using System;
using System.Drawing;
using System.Linq;
using System.Reflection;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class OptionsControls
    {
        private const float WidthUnits = 244f;
        private const float BarUnits = 3f;
        private const float OnePixel = 1.6f;
        private const BindingFlags Any =
            BindingFlags.Instance | BindingFlags.Static
            | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly GameControls game;
        private readonly GameMembers members;

        public OptionsControls(GameControls game)
        {
            this.game = game;
            members = game.Members;
        }

        public object Button(string text, Color colour, Action press)
        {
            EventHandler pressed = (_, __) => press();
            return Make("optionsButton",
                text, game.Colour(colour), pressed);
        }

        public object Label(string text)
        {
            return Make("optionsLabel", text, null);
        }

        public object TextBox(string label, object setting)
        {
            return Make("optionsTextBox", label, setting, false);
        }

        public object Checkbox(string label, object setting)
        {
            return Make("optionsCheckbox",
                label, string.Empty, setting, null);
        }

        public object Dropdown(
            string label, object setting, params string[] values)
        {
            Type row = members.Type("optionsRow");
            Array rows = Array.CreateInstance(row, values.Length);
            for (int index = 0; index < values.Length; index++)
            {
                rows.SetValue(Create(row, new object?[]
                {
                    values[index], values[index],
                }), index);
            }
            Type dropdown = members.Type("optionsDropdown")
                .MakeGenericType(typeof(string));
            return Create(dropdown,
                new object?[] { label, rows, setting, null });
        }

        public object Section(string title, object[] items)
        {
            object section = Make("optionsSection", title, null);
            Type item = members.Type("optionsItem");
            Array children = Array.CreateInstance(item, items.Length);
            items.CopyTo(children, 0);
            section.GetType().GetMethod("SetChildren", Any)!
                .Invoke(section, new object[] { children });
            return section;
        }

        public void SetText(object control, string text)
        {
            control.GetType()
                .GetMethods(Any | BindingFlags.DeclaredOnly)
                .Single(method => !method.IsStatic
                    && method.ReturnType == typeof(void)
                    && method.GetParameters().Length == 1
                    && method.GetParameters()[0].ParameterType
                        == typeof(string))
                .Invoke(control, new object[] { text });
        }

        public static string TypedText(object textBox)
        {
            object input = textBox.GetType().GetFields(Any)
                .Where(field => field.FieldType
                    .GetMethod("GetText", Any) != null)
                .Select(field => field.GetValue(textBox)!)
                .First(value => value.GetType()
                    .GetMethod("HandleKey", Any) != null);
            return (string)input.GetType()
                .GetMethod("GetText", Any)!.Invoke(input, null)!;
        }

        public object AddBar(object control, Color colour)
        {
            MethodInfo setSize = members.Method("optionsSetSize");
            object size = members.Method("optionsSize")
                .Invoke(control, null)!;
            float height = Convert.ToSingle(
                size.GetType().GetField("Y", Any)!.GetValue(size));
            ConstructorInfo make = members.Constructor("sprite");
            ParameterInfo[] wanted = make.GetParameters();
            const int layer = 6;
            object bar = make.Invoke(new[]
            {
                members.Field("whitePixel").GetValue(null),
                Enum.ToObject(wanted[1].ParameterType, layer),
                Enum.ToObject(wanted[2].ParameterType, 0),
                Enum.ToObject(wanted[3].ParameterType, 0),
                Vector(0, height),
            });
            members.Field("spriteScale").SetValue(bar, OnePixel);
            members.Field("spriteColour")
                .SetValue(bar, game.Colour(colour));
            SetBar(bar, 0);
            object sprites =
                members.Field("optionsSprites").GetValue(control)!;
            members.Method("addSprite")
                .Invoke(sprites, new[] { bar });
            setSize.Invoke(control, new[]
            {
                Vector(WidthUnits, height + BarUnits),
            });
            return bar;
        }

        public void SetBar(object bar, double share)
        {
            members.Field("spriteStretch").SetValue(
                bar, Vector((float)(WidthUnits * share), BarUnits));
        }

        private object Vector(float x, float y)
        {
            return Activator.CreateInstance(
                members.Field("spriteStretch").FieldType, x, y)!;
        }

        private object Make(string name, params object?[] arguments)
        {
            return Create(members.Type(name), arguments);
        }

        private static object Create(Type type, object?[] arguments)
        {
            ConstructorInfo make = type.GetConstructors(Any)
                .Where(method => !method.IsStatic)
                .Single(method => Fits(method, arguments));
            return make.Invoke(arguments);
        }

        private static bool Fits(
            ConstructorInfo make, object?[] arguments)
        {
            ParameterInfo[] wanted = make.GetParameters();
            return wanted.Length == arguments.Length
                && wanted.Zip(arguments, (parameter, value) =>
                    value == null
                        ? !parameter.ParameterType.IsValueType
                        : parameter.ParameterType.IsInstanceOfType(value))
                    .All(fits => fits);
        }
    }
}
