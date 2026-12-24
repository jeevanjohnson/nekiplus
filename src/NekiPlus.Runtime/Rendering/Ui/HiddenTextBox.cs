using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // neki's own option text box, never shown. It takes the typing and saves
    // the setting, so only the look is ours.
    public sealed class HiddenTextBox : IDisposable
    {
        private const int BlinkMs = 500;
        private const BindingFlags Any = BindingFlags.Instance
            | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly object box;
        private readonly Func<string> read;
        private readonly EventHandler startTyping;
        private readonly TextBoxBase typed;

        public HiddenTextBox(GameMembers members, object setting)
        {
            box = Make(members.Type("optionsTextBox"), setting);
            object input = Values(box).Single(value =>
                value.GetType().GetMethod("HandleKey", Any) != null);
            read = (Func<string>)Delegate.CreateDelegate(
                typeof(Func<string>), input,
                input.GetType().GetMethod("GetText", Any)!);
            startTyping = ClickOf(members, input);
            typed = Values(input).OfType<Control>()
                .SelectMany(AllInside).OfType<TextBoxBase>().First();
        }

        public bool IsTyping => typed.Focused;

        public int Caret => typed.SelectionStart;

        public bool ShowsCaret => IsTyping
            && Environment.TickCount / BlinkMs % 2 == 0;

        public string Text => read();

        public void StartTyping()
        {
            startTyping(this, EventArgs.Empty);
        }

        public void Dispose()
        {
            ((IDisposable)box).Dispose();
        }

        private static object Make(Type type, object setting)
        {
            const int labelSettingAndSecret = 3;
            return type.GetConstructors(Any).Single(make =>
            {
                ParameterInfo[] wanted = make.GetParameters();
                return wanted.Length == labelSettingAndSecret
                    && wanted[0].ParameterType == typeof(string)
                    && wanted[1].ParameterType.IsInstanceOfType(setting);
            }).Invoke(new[] { string.Empty, setting, false });
        }

        private static EventHandler ClickOf(
            GameMembers members, object input)
        {
            Type sprite = members.Method("whenClicked").DeclaringType!;
            FieldInfo clicked = sprite
                .GetFields(Any | BindingFlags.DeclaredOnly)
                .Single(field => field.FieldType == typeof(EventHandler));
            return Values(input)
                .Where(sprite.IsInstanceOfType)
                .Select(clicked.GetValue)
                .OfType<EventHandler>()
                .Single();
        }

        private static IEnumerable<object> Values(object owner)
        {
            return owner.GetType().GetFields(Any)
                .Where(field => !field.FieldType.IsValueType)
                .Select(field => field.GetValue(owner))
                .Where(value => value != null)!;
        }

        private static IEnumerable<Control> AllInside(Control control)
        {
            return control.Controls.Cast<Control>()
                .SelectMany(AllInside).Prepend(control);
        }
    }
}
