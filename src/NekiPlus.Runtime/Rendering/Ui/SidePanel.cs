using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class SidePanel : IDisposable
    {
        private const float PadUnits = 14f;
        private const float TabUnits = 21f;
        private const float GapUnits = 8f;
        private const float WheelUnits = 30f;
        private const float PositionUnits = 1.5f;
        private const float RoomForLastBarUnits = 4f;

        private readonly LiveSettings settings;
        private readonly ChoiceMenu menu;
        private readonly IPanelTab[] tabs;
        private readonly PanelFoot foot;
        private IPanelTab tab;
        private RectangleF seen;
        private float scroll;
        private float mostScroll;

        public SidePanel(Studio studio, GameFiles files,
            LiveSettings settings, LookShelf shelf,
            ChoiceMenu menu, Action render)
        {
            this.settings = settings;
            this.menu = menu;
            Surface = new Surface(Paint);
            tabs = new IPanelTab[]
            {
                new VideoTab(studio, Surface.Change),
                new SoundTab(studio, Surface.Change),
                new LookTab(studio, shelf, Surface.Change),
            };
            tab = tabs.FirstOrDefault(
                other => other.Name == settings.Tab) ?? tabs[0];
            foot = new PanelFoot(studio, files, Surface.Change, render);
        }

        public Surface Surface { get; }

        public float Unit { get; set; }

        public Size Screen { get; set; }

        public bool KeyDown(Keys key)
        {
            return tab.KeyDown(key);
        }

        public void Wheel(int clicks)
        {
            float wanted = scroll - (clicks * WheelUnits * Unit);
            scroll = Math.Max(0, Math.Min(mostScroll, wanted));
            Surface.Change();
        }

        public void Draw(Stage stage)
        {
            Surface.Draw(stage, Unit);
            tab.Draw(stage, Unit);
        }

        public void Dispose()
        {
            foreach (IPanelTab other in tabs)
            {
                other.Dispose();
            }
        }

        private void Paint(Painter painter)
        {
            RectangleF place = painter.Place;
            painter.Fill(new RectangleF(place.X, place.Y,
                painter.Units(0.5f), place.Height), Theme.Line);
            place.Inflate(
                -painter.Units(PadUnits), -painter.Units(PadUnits));
            RectangleF top = place;
            top.Height = painter.Units(TabUnits);
            painter.Segments(top, tabs.Select(other => other.Name).ToList(),
                Array.IndexOf(tabs, tab), index => Open(tabs[index]));
            float end = foot.Paint(painter, place, OpenMenu);
            seen = RectangleF.FromLTRB(place.X,
                top.Bottom + painter.Units(GapUnits), place.Right,
                end - painter.Units(GapUnits));
            painter.Within(seen, () => PaintTab(painter));
            PaintPosition(painter);
        }

        private void PaintTab(Painter painter)
        {
            RectangleF all = seen;
            all.Y -= scroll;
            PanelRows rows = new PanelRows(painter, all, OpenMenu);
            tab.Paint(rows);
            float height = rows.Bottom - all.Y
                + painter.Units(RoomForLastBarUnits);
            mostScroll = Math.Max(0, height - seen.Height);
            if (scroll > mostScroll)
            {
                scroll = mostScroll;
                Surface.Change();
            }
        }

        private void PaintPosition(Painter painter)
        {
            if (mostScroll == 0)
            {
                return;
            }
            float all = seen.Height + mostScroll;
            painter.Fill(new RectangleF(
                seen.Right + painter.Units(PadUnits / 2),
                seen.Y + (seen.Height * scroll / all),
                painter.Units(PositionUnits),
                seen.Height * seen.Height / all), Theme.AccentLine);
        }

        private void Open(IPanelTab wanted)
        {
            tab.Leave();
            tab = wanted;
            scroll = 0;
            settings.Tab = wanted.Name;
            Surface.Change();
        }

        private void OpenMenu(RectangleF under,
            IReadOnlyList<(string, Action)> choices)
        {
            menu.Open(under, Unit, Screen, choices);
        }
    }
}
