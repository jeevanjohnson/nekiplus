using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using NekiPlus.Runtime.Rendering.Client;
using NekiPlus.Runtime.Rendering.Gl;
using NekiPlus.Runtime.Rendering.Remote;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // nekiplus's own tab, the last one in neki's options.
    public sealed class OptionsTab
    {
        private const string Title = "nekiplus";
        private const float HeadUnits = 54f;
        private const float GroupTitleUnits = 18f;
        private const float RoundUnits = 11f;
        private const BindingFlags Any = BindingFlags.Instance
            | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly GameControls game;
        private readonly GameMembers members;
        private readonly RenderQueue queue;
        private readonly Action openQueue;
        private readonly Action openLogoColours;
        private readonly List<OptionCard> cards = new List<OptionCard>();
        private HiddenTextBox? name;
        private TabIcon? icon;

        public OptionsTab(
            GameControls game, RenderQueue queue,
            Action openQueue, Action openLogoColours)
        {
            this.game = game;
            this.queue = queue;
            this.openQueue = openQueue;
            this.openLogoColours = openLogoColours;
            members = game.Members;
        }

        // neki builds its options again after some changes.
        public void AddTo(object options)
        {
            LiveSettings live = game.Settings;
            name?.Dispose();
            name = new HiddenTextBox(
                members, live.Setting(LiveSettings.NameKey));
            Size screen = new RemoteWindow(members).Size;
            cards.Clear();
            cards.Add(new OptionCard(members, screen, HeadUnits,
                PaintHead, () => string.Empty));
            cards.Add(Card(screen, new LeaderboardOptions(live)));
            cards.Add(Card(screen,
                new ReplayOptions(live, queue, openQueue)));
            cards.Add(Card(screen, new FileOptions(game, name)));
            cards.Add(Card(screen, new NoticeOptions(live)));
            cards.Add(Card(screen, new LogoOptions(openLogoColours)));
            members.Method("addOption")
                .Invoke(options, new[] { MakeTab() });
            icon = new TabIcon(members, options);
        }

        public void Update()
        {
            icon?.Update();
            Size screen = GlState.ScreenSize();
            bool isMinimised = screen.Width == 0 || screen.Height == 0;
            foreach (OptionCard card in cards)
            {
                if (!isMinimised)
                {
                    card.Fit(screen);
                }
                card.Update(game.Cursor);
            }
        }

        private OptionCard Card(Size screen, IOptionGroup group)
        {
            OptionCard card = new OptionCard(members, screen,
                GroupTitleUnits + group.RowUnits,
                paint => PaintGroup(paint, group), () => group.Shown);
            card.FindBy(Title);
            card.FindBy(group.Words);
            card.WhenClicked(() => card.Press(game.Cursor));
            return card;
        }

        private object MakeTab()
        {
            const int anyTitleAndIcon = 0;
            Type type = members.Type("optionsTab");
            ConstructorInfo make = type.GetConstructors(Any).Single();
            object tab = make.Invoke(make.GetParameters()
                .Select(wanted => Enum.ToObject(
                    wanted.ParameterType, anyTitleAndIcon))
                .ToArray());
            NameTab(type, tab);
            Array items = Array.CreateInstance(
                members.Type("optionsItem"), cards.Count);
            cards.Select(card => card.Item).ToArray().CopyTo(items, 0);
            type.GetMethod("SetChildren", Any)!
                .Invoke(tab, new object[] { items });
            return tab;
        }

        // The first card paints the title, so neki's own stays empty.
        private void NameTab(Type type, object tab)
        {
            MethodInfo say = members.Method("setText");
            object heading = type.GetFields(Any)
                .Single(field => field.FieldType == say.DeclaringType)
                .GetValue(tab)!;
            say.Invoke(heading, new object[] { string.Empty });
            members.Field("optionsTabTitle").SetValue(tab, Title);
            IList words =
                (IList)members.Field("optionsWords").GetValue(tab)!;
            words.Clear();
            words.Add(Title);
        }

        private void PaintGroup(Painter paint, IOptionGroup group)
        {
            const float titleLeft = 10f;
            const float titleHeight = 14f;
            RectangleF place = paint.Place;
            paint.Text(group.Title, new RectangleF(
                place.X + paint.Units(titleLeft), place.Y,
                place.Width, paint.Units(titleHeight)),
                Theme.Accent, isBold: true, units: 9.5f);
            RectangleF card = RectangleF.FromLTRB(place.Left,
                place.Top + paint.Units(GroupTitleUnits),
                place.Right, place.Bottom);
            paint.Box(card, Theme.SolidCard, Theme.Line, RoundUnits);
            group.Paint(new OptionRows(paint, game.Settings, card));
        }

        private static void PaintHead(Painter paint)
        {
            const float titleUnits = 36f;
            const float tagUnits = 13f;
            RectangleF place = paint.Place;
            place.Height = paint.Units(titleUnits);
            paint.Text(Title, place, Theme.Text,
                StringAlignment.Center, units: 23f);
            place.Y = place.Bottom;
            place.Height = paint.Units(tagUnits);
            paint.Text("your extras, in one place", place,
                Theme.SoftText, StringAlignment.Center);
        }
    }
}
