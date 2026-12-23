using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using NekiPlus.Runtime.Rendering;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Makes the song select button from the patched neki's own text class
    // and presses it, without starting neki.
    public sealed class ButtonCheck
    {
        private const BindingFlags Any = BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic;

        private readonly GameMembers members;
        private readonly Report report;

        public ButtonCheck(GameMembers members, Report report)
        {
            this.members = members;
            this.report = report;
        }

        public static void Run(string osuFolder, string executable,
            string workFolder, Report report)
        {
            Assembly neki = PatchedGame.Load(osuFolder, executable, workFolder);
            new ButtonCheck(GameMembers.Load(neki), report).Run();
        }

        private void Run()
        {
            SetScreenSize();
            object layer = Activator.CreateInstance(
                members.Method("addSprite").DeclaringType!, true)!;
            int presses = 0;
            GameTextButton button = new GameTextButton(members, layer,
                "friends · 1", new RectangleF(1, 2, 3, 4), () => presses++);
            Type kind = members.Constructor("newText").DeclaringType!;
            object text = Fields(layer.GetType())
                .Select(field => field.GetValue(layer)).OfType<IList>()
                .SelectMany(list => list.Cast<object>())
                .Single(sprite => sprite.GetType() == kind);
            EventHandler[] handlers = Fields(kind)
                .Where(field => field.FieldType == typeof(EventHandler))
                .Select(field => field.GetValue(text))
                .OfType<EventHandler>().ToArray();
            foreach (EventHandler handler in handlers)
            {
                handler(text, EventArgs.Empty);
            }
            report.Check("the button hears enter, leave and press",
                handlers.Length == 3 && presses == 1, presses + " press");
            button.Say("friends · 2");
            string words = (string)kind.GetMethod("GetText", Any)!
                .Invoke(text, null)!;
            report.Check("the button's count changes",
                words == "friends · 2", words);
        }

        // neki makes this when it starts, at its smallest size.
        private void SetScreenSize()
        {
            int[] smallest = { 640, 480, 768 };
            FieldInfo size = members.Field("mode").DeclaringType!
                .GetFields(Any).Single(field => field.IsStatic
                    && Numbers(field.FieldType).SequenceEqual(smallest));
            size.SetValue(null, Activator.CreateInstance(size.FieldType, true));
        }

        private static IEnumerable<int> Numbers(Type type)
        {
            FieldInfo[] parts = type.GetFields(Any);
            bool isSimple = parts.Length == 3
                && parts.All(part => part.FieldType == typeof(int))
                && type.GetConstructor(Any, null, Type.EmptyTypes, null) != null;
            if (!isSimple)
            {
                return Enumerable.Empty<int>();
            }
            object made = Activator.CreateInstance(type, true)!;
            return parts.Select(part => (int)part.GetValue(made)!);
        }

        private static IEnumerable<FieldInfo> Fields(Type? type)
        {
            for (; type != null; type = type.BaseType)
            {
                foreach (FieldInfo field in type.GetFields(
                    Any | BindingFlags.DeclaredOnly))
                {
                    yield return field;
                }
            }
        }
    }
}
