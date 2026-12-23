using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Uses a page with made-up mouse moves, in the page's own units, and
    // saves what it looks like.
    public sealed class PageMouse
    {
        private readonly HiddenScreen screen;
        private readonly string pictures;
        private readonly float unit;

        public PageMouse(HiddenScreen screen, string pictures)
        {
            this.screen = screen;
            this.pictures = Directory.CreateDirectory(pictures).FullName;
            unit = Painter.UnitFor(screen.Size);
        }

        public void Click(IPage page, PointF place)
        {
            Drag(page, place, place);
        }

        public void Drag(IPage page, PointF from, PointF to)
        {
            page.MouseMove(Spot(from));
            page.MouseDown(Spot(from));
            page.MouseMove(Spot(to));
            page.MouseUp();
            screen.Draw(page.Draw);
        }

        public PointF Spot(PointF place)
        {
            return new PointF(place.X * unit, place.Y * unit);
        }

        public PointF Middle(RectangleF place)
        {
            return new PointF((place.X + (place.Width / 2)) / unit,
                (place.Y + (place.Height / 2)) / unit);
        }

        public bool Wait(double seconds, Action<Stage> draw, Func<bool> isDone)
        {
            DateTime end = DateTime.UtcNow.AddSeconds(seconds);
            while (DateTime.UtcNow < end)
            {
                screen.Draw(draw);
                if (isDone())
                {
                    return true;
                }
                Thread.Sleep(5);
            }
            return false;
        }

        public void Save(string name, Action<Stage> draw)
        {
            screen.Draw(draw);
            screen.Save(Path.Combine(pictures, name + ".png"));
        }

        public static T Hidden<T>(object owner, string field)
        {
            return (T)owner.GetType().GetField(field, BindingFlags.Instance
                | BindingFlags.NonPublic)!.GetValue(owner);
        }
    }
}
