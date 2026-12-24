using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NekiPlus.Runtime.Logo;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Picks logo colours on the real page, with the logo of the patcher.
    public sealed class LogoCheck
    {
        // Places on the screen, counted in its own units.
        private static readonly RectangleF Area = new RectangleF(675, 89, 204, 204);
        private static readonly PointF Letters = new PointF(829, 68);
        private static readonly PointF BlueHue = new PointF(811, 309.5f);
        private static readonly PointF Hex = new PointF(711, 349);
        private static readonly PointF Red = new PointF(772, 349);
        private static readonly PointF Reset = new PointF(707, 475);
        private static readonly PointF Cancel = new PointF(777, 475);
        private static readonly PointF Done = new PointF(847, 475);
        private static readonly PointF Outside = new PointF(200, 250);

        private readonly HiddenScreen screen;
        private readonly Report report;
        private readonly PageMouse mouse;
        private readonly LogoPicture logo;
        private readonly List<LogoColours> saved = new List<LogoColours>();
        private LogoColours shown = LogoColours.Usual;
        private LogoColoursPage page;
        private int closed;

        public LogoCheck(HiddenScreen screen, Report report,
            string logo, string pictures)
        {
            this.screen = screen;
            this.report = report;
            mouse = new PageMouse(screen, pictures);
            using Bitmap picture = new Bitmap(logo);
            this.logo = new LogoPicture(picture);
            CheckUsual(picture);
            page = Open();
        }

        public void Run()
        {
            mouse.Wait(0.5, page.Draw, () => false);
            Save("1 usual");
            CheckArea();
            CheckTyping();
            CheckLetters();
            CheckClosing();
            page.Closed();
        }

        private void CheckUsual(Bitmap picture)
        {
            using Bitmap same = logo.In(LogoColours.Usual);
            int changed = Enumerable.Range(0, picture.Width).Sum(x =>
                Enumerable.Range(0, picture.Height).Count(y =>
                    picture.GetPixel(x, y) != same.GetPixel(x, y)));
            report.Check("the usual colours change no pixel of the logo",
                changed == 0, changed + " changed");
        }

        private void CheckArea()
        {
            mouse.Click(page, BlueHue);
            mouse.Drag(page, Middle, new PointF(Area.Right + 60, Area.Top - 60));
            Save("2 dragged past the corner");
            Color inside = shown.Inside;
            report.Check("a drag past the corner picks the pure hue",
                inside.B == 255 && inside.R < 10 && inside.G < 10,
                ColourText.Of(inside));
            mouse.Drag(page, Middle, new PointF(Area.X - 60, Area.Bottom + 60));
            report.Check("a drag past the other corner picks black",
                ColourText.Of(shown.Inside) == "#000000",
                ColourText.Of(shown.Inside));
            mouse.Click(page, new PointF(Area.Right - 0.5f, Area.Y + 0.5f));
            report.Check("the hue is still there after black",
                shown.Inside.B > 250 && shown.Inside.R < 10,
                ColourText.Of(shown.Inside));
        }

        private void CheckTyping()
        {
            mouse.Click(page, Hex);
            Save("3 hex opened");
            Press(Keys.D3, Keys.A, Keys.D9);
            Save("4 short hex");
            report.Check("a short hex is taken while typing",
                ColourText.Of(shown.Inside) == "#33AA99",
                ColourText.Of(shown.Inside));
            mouse.Click(page, Red);
            Press(Keys.D3, Keys.D0, Keys.D0);
            Save("5 wrong red");
            report.Check("a wrong number keeps the last good colour",
                ColourText.Of(shown.Inside) == "#1EAA99",
                ColourText.Of(shown.Inside));
        }

        private void CheckLetters()
        {
            string inside = ColourText.Of(shown.Inside);
            mouse.Click(page, Letters);
            mouse.Click(page, new PointF(Area.X + 100, Area.Y + 10));
            Save("6 letters");
            report.Check("letters change alone",
                ColourText.Of(shown.Inside) == inside
                    && shown.Letters != LogoColours.Usual.Letters,
                ColourText.Of(shown.Letters));
        }

        private void CheckClosing()
        {
            LogoColours picked = shown;
            mouse.Click(page, Outside);
            report.Check("a click outside changes and closes nothing",
                closed == 0 && shown.Equals(picked), "");
            mouse.Click(page, Done);
            report.Check("done saves both colours and closes",
                closed == 1 && saved.Single().Equals(picked), "");
            page = Open();
            mouse.Wait(0.5, page.Draw, () => false);
            mouse.Click(page, Reset);
            Save("7 reset");
            report.Check("reset shows the usual colours",
                shown.Equals(LogoColours.Usual) && saved.Count == 1, "");
            mouse.Click(page, Cancel);
            report.Check("cancel brings the saved colours back",
                closed == 2 && shown.Equals(picked) && saved.Count == 1, "");
            page = Open();
            mouse.Click(page, Reset);
            bool wasReset = shown.Equals(LogoColours.Usual);
            Press(Keys.Escape);
            report.Check("so does escape",
                wasReset && closed == 3 && shown.Equals(picked) && saved.Count == 1, "");
            page = Open();
            mouse.Click(page, Reset);
            Press(Keys.Enter);
            report.Check("enter is done",
                closed == 4 && saved.Last().Equals(LogoColours.Usual), "");
        }

        private static PointF Middle => new PointF(
            Area.X + (Area.Width / 2), Area.Y + (Area.Height / 2));

        private LogoColoursPage Open()
        {
            LogoColoursPage? opened = null;
            opened = new LogoColoursPage(new LogoColourEditor(
                saved.LastOrDefault() ?? LogoColours.Usual,
                colours => shown = colours, saved.Add), logo, () =>
            {
                closed++;
                opened!.Closed();
            });
            screen.Draw(opened.Draw);
            return opened;
        }

        private void Press(params Keys[] keys)
        {
            foreach (Keys key in keys)
            {
                page.KeyDown(key);
            }
            screen.Draw(page.Draw);
        }

        private void Save(string name)
        {
            mouse.Save("logo " + name, page.Draw);
        }
    }
}
