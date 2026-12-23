using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using NekiPlus.Runtime;
using NekiPlus.Runtime.Rendering.Ui;

namespace ScreenCheck
{
    // Uses the friends page with a throwaway list and made-up players.
    public sealed class FriendsCheck
    {
        private const string Profile = "me";
        private const float RowStep = 28f;
        private static readonly PointF Outside = new PointF(200, 250);
        private static readonly PointF FirstRemove = new PointF(853, 117);
        private static readonly PointF Undo = new PointF(819.6f, 95);
        private static readonly PointF Clone = new PointF(716, 476);
        private static readonly PointF ClearAll = new PointF(856, 476);
        private static readonly PointF Cancel = new PointF(859, 476);
        private static readonly PointF Yes = new PointF(810, 476);

        private readonly HiddenScreen screen;
        private readonly Report report;
        private readonly PageMouse mouse;
        private readonly FriendBook book;
        private readonly ProfilePictures pictures;
        private readonly FriendsPage page;
        private string asked = string.Empty;
        private int closed;
        private int failures;

        public FriendsCheck(HiddenScreen screen, Report report, string pictures)
        {
            this.screen = screen;
            this.report = report;
            mouse = new PageMouse(screen, pictures);
            string path = Path.Combine(pictures, FriendBook.FileName);
            File.Delete(path);
            book = new FriendBook(path);
            this.pictures = new ProfilePictures(PictureOf);
            page = new FriendsPage(new FriendEditor(book, Profile,
                new FriendEditorCalls(Find, Profiles, work => work(),
                    work => work(), () => { })), this.pictures,
                () => closed++);
        }

        private List<Friend> Friends => book.Of(Profile);

        public void Run()
        {
            mouse.Save("friends 0 sliding in", page.Draw);
            mouse.Wait(0.5, page.Draw, () => false);
            Save("1 empty");
            CheckTyping();
            Fill(30);
            CheckPictures();
            CheckScroll();
            CheckRemove();
            CheckClone();
            CheckClear();
            CheckClosing();
            page.Closed();
        }

        private void CheckTyping()
        {
            Press(Keys.A, Keys.N, Keys.N, Keys.Back, Keys.N);
            Save("2 typing");
            Press(Keys.Enter);
            Save("3 added");
            report.Check("a typed name is looked up and added",
                asked == "ann" && Friends.Single().Name == "ann", asked);
            Press(Keys.X, Keys.Enter);
            Save("4 not found");
            report.Check("an unknown name adds nothing", Friends.Count == 1, "");
            Press(Keys.Back);
        }

        private void CheckPictures()
        {
            bool arrived = mouse.Wait(5, page.Draw,
                () => pictures.Loaded > 5 && failures > 0);
            report.Check("pictures arrive for the friends in view only",
                arrived && pictures.Loaded < Friends.Count,
                pictures.Loaded + " of " + Friends.Count);
            int before = failures;
            screen.Draw(page.Draw);
            page.MouseMove(mouse.Spot(Undo));
            screen.Draw(page.Draw);
            report.Check("a missing picture is asked for once",
                failures == before, failures.ToString());
        }

        private void CheckScroll()
        {
            Save("5 thirty friends");
            page.Wheel(mouse.Spot(FirstRemove), -100, false);
            Save("6 the last friends");
            page.Wheel(mouse.Spot(FirstRemove), 100, false);
            screen.Draw(page.Draw);
        }

        private void CheckRemove()
        {
            PointF second = new PointF(FirstRemove.X, FirstRemove.Y + RowStep);
            string wanted = Friends[1].Name;
            mouse.Click(page, second);
            Save("7 removed");
            report.Check("remove takes out the friend it stands beside",
                Friends.Count == 29 && Friends.All(one => one.Name != wanted), wanted);
            mouse.Click(page, Undo);
            Save("8 undone");
            report.Check("undo puts them back in place",
                Friends.Count == 30 && Friends[1].Name == wanted, "");
        }

        private void CheckClone()
        {
            mouse.Click(page, Clone);
            Save("9 pick a profile");
            mouse.Click(page, new PointF(849, FirstRemove.Y));
            report.Check("an empty profile gets the list at once",
                book.Of("alt").Count == 30, "");
            mouse.Click(page, Clone);
            mouse.Click(page, new PointF(849, FirstRemove.Y + RowStep));
            Save("10 replace");
            report.Check("a profile with friends is asked about first",
                book.Of("mania").Count == 1, "");
            mouse.Click(page, Yes);
            Save("11 copied");
            report.Check("yes replaces its list",
                book.Of("mania").Count == 30 && Friends.Count == 30, "");
        }

        private void CheckClear()
        {
            mouse.Click(page, ClearAll);
            Save("12 clear all");
            mouse.Click(page, Cancel);
            report.Check("cancel keeps everyone", Friends.Count == 30, "");
            mouse.Click(page, ClearAll);
            Press(Keys.Escape);
            report.Check("escape takes the question back",
                Friends.Count == 30 && closed == 0, "");
            mouse.Click(page, ClearAll);
            mouse.Click(page, Yes);
            Save("13 cleared");
            report.Check("yes empties the list", Friends.Count == 0, "");
        }

        private void CheckClosing()
        {
            Press(Keys.Escape);
            mouse.Click(page, Outside);
            report.Check("escape and a click outside close it", closed == 2, "");
        }

        // Player 12 has no picture and player 13's is not one.
        private byte[] PictureOf(long player)
        {
            if (player == 12)
            {
                Interlocked.Increment(ref failures);
                throw new WebException();
            }
            if (player == 13)
            {
                return new byte[] { 1, 2, 3 };
            }
            using Bitmap picture = new Bitmap(256, 256);
            using Graphics graphics = Graphics.FromImage(picture);
            graphics.Clear(Color.FromArgb(
                (int)(player * 53 % 256), 120, 200));
            graphics.FillRectangle(Brushes.White, 96, 40, 64, 176);
            using MemoryStream file = new MemoryStream();
            picture.Save(file, ImageFormat.Png);
            return file.ToArray();
        }

        private string Find(string name)
        {
            asked = name;
            return name == "ann" ? "{\"id\":2,\"username\":\"ann\"}" : "null";
        }

        private List<string> Profiles()
        {
            book.Set("mania", book.Of("mania").Count > 0
                ? book.Of("mania") : new List<Friend> { new Friend(5, "zed") });
            return new List<string> { "ME", "alt", "mania" };
        }

        private void Fill(int count)
        {
            string[] names =
            {
                "mochi", "Tidepool", "nocturne", "bento box", "[Kestrel]-_ 15gW"
            };
            book.Set(Profile, Enumerable.Range(0, count).Select(index => new Friend(
                index + 10, names[index % names.Length] + (index < names.Length
                    ? "" : " " + index))).ToList());
            page.MouseMove(mouse.Spot(FirstRemove));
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
            mouse.Save("friends " + name, page.Draw);
        }
    }
}
