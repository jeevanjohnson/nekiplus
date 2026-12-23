using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Slides in at the right, so what is on the left stays in view.
    public sealed class FriendsPage : IPage
    {
        private const int LongestName = 20;
        private const float WidthUnits = 230f;
        private const float MarginUnits = 8f;
        private const float PadUnits = 13f;
        private const float RoundUnits = 14f;
        private const float GapUnits = 6f;
        private const float TitleUnits = 26f;
        private const float TitleSize = 21f;
        private const float LineUnits = 13f;
        private const float EntryUnits = 20f;
        private const double SlideMs = 220;

        private readonly FriendEditor editor;
        private readonly ProfilePictures pictures;
        private readonly Action close;
        private readonly TextEntry name = new TextEntry(
            LongestName, letter => !char.IsControl(letter));
        private readonly FriendRows rows;
        private readonly FriendsFoot foot;
        private readonly Surface surface;
        private readonly SurfaceGroup surfaces;
        private readonly Backdrop backdrop = new Backdrop();
        private readonly Stopwatch opened = new Stopwatch();
        private bool showsProfiles;
        private int shownPictures;

        public FriendsPage(
            FriendEditor editor, ProfilePictures pictures, Action close)
        {
            this.editor = editor;
            this.pictures = pictures;
            this.close = close;
            pictures.RetryFailed();
            rows = new FriendRows(editor, pictures);
            foot = new FriendsFoot(editor);
            surface = new Surface(Paint);
            surfaces = new SurfaceGroup(surface);
            editor.Changed += Update;
            editor.Added += ShowNewFriend;
        }

        public void Draw(Stage stage)
        {
            opened.Start();
            ShowNewPictures();
            float unit = Painter.UnitFor(stage.Size);
            float margin = MarginUnits * unit;
            float width = WidthUnits * unit;
            surface.Place = Rectangle.Round(new RectangleF(
                stage.Size.Width - margin - width, margin,
                width, stage.Size.Height - (margin * 2)));
            RectangleF now = surface.Place;
            now.X += LeftToSlide() * (width + margin);
            backdrop.Draw(stage, now, RoundUnits * unit);
            surface.DrawAt(stage, unit, now.Location);
        }

        public void MouseDown(PointF point)
        {
            if (!surfaces.IsOver(point))
            {
                close();
                return;
            }
            surfaces.MouseDown(point);
        }

        public void MouseMove(PointF point)
        {
            surfaces.MouseMove(point);
        }

        public void MouseUp()
        {
            surfaces.MouseUp();
        }

        public void Wheel(PointF point, int clicks, bool withControl)
        {
            rows.Scroll(-clicks);
            surface.Change();
        }

        public void KeyDown(Keys key)
        {
            switch (key)
            {
                case Keys.Escape when editor.Step == FriendEditorStep.List:
                    close();
                    break;
                case Keys.Escape:
                    editor.Cancel();
                    break;
                case Keys.Enter:
                    Add();
                    break;
                default:
                    name.Type(Typing.Letters(key));
                    surface.Change();
                    break;
            }
        }

        public void Closed()
        {
            surfaces.Dispose();
            backdrop.Dispose();
        }

        // Quick at first, then slower: 1 is off the screen, 0 in place.
        private float LeftToSlide()
        {
            double left = 1 - Math.Min(
                1, opened.Elapsed.TotalMilliseconds / SlideMs);
            return (float)(left * left * left);
        }

        private void ShowNewPictures()
        {
            int loaded = pictures.Loaded;
            if (loaded != shownPictures)
            {
                shownPictures = loaded;
                surface.Change();
            }
        }

        private void Add()
        {
            editor.Add(name.Text);
        }

        private void Update()
        {
            bool showedProfiles = showsProfiles;
            showsProfiles = editor.Step == FriendEditorStep.PickProfile;
            if (showsProfiles != showedProfiles)
            {
                rows.ShowFirst();
            }
            surface.Change();
        }

        private void ShowNewFriend()
        {
            name.Open(string.Empty);
            rows.ShowLast();
            surface.Change();
        }

        private void Paint(Painter painter)
        {
            painter.Box(painter.Place,
                Color.Transparent, Theme.LineHover, RoundUnits);
            RectangleF inside = painter.Place;
            inside.Inflate(
                -painter.Units(PadUnits), -painter.Units(PadUnits));
            float gap = painter.Units(GapUnits);
            float top = PaintHead(painter, inside);
            top = PaintEntry(painter, inside, top + gap);
            top = PaintNote(painter, inside, top + (gap / 2));
            float bottom = foot.Paint(painter, inside);
            rows.Paint(painter, RectangleF.FromLTRB(inside.X,
                top + (gap / 2), inside.Right, bottom - gap));
        }

        private float PaintHead(Painter painter, RectangleF inside)
        {
            RectangleF line = inside;
            line.Height = painter.Units(TitleUnits);
            painter.Text("friends", line, Theme.Text,
                StringAlignment.Center, false, TitleSize);
            float size = painter.Units(Painter.PillUnits);
            painter.Pill("×", new RectangleF(
                inside.Right - size, inside.Y, size, size), close);
            line.Y = line.Bottom;
            line.Height = painter.Units(LineUnits);
            painter.Text(FriendWords.Whose(
                editor.Profile, editor.Friends.Count), line,
                Theme.Muted, StringAlignment.Center);
            return line.Bottom;
        }

        private float PaintEntry(
            Painter painter, RectangleF inside, float top)
        {
            const string add = "add";
            float width = painter.PillWidth(add);
            RectangleF button = new RectangleF(inside.Right - width,
                top, width, painter.Units(EntryUnits));
            painter.Pill(add, button, Add, PillKind.Picked);
            painter.Entry(name.Text, RectangleF.FromLTRB(inside.X, top,
                button.X - painter.Units(GapUnits), button.Bottom),
                editor.Tone != FriendNoteTone.Bad,
                "add by osu! username");
            return button.Bottom;
        }

        private float PaintNote(
            Painter painter, RectangleF inside, float top)
        {
            const string undo = "undo";
            RectangleF line = new RectangleF(inside.X, top,
                inside.Width, painter.Units(LineUnits));
            if (!editor.CanUndo)
            {
                painter.Text(editor.Note, line,
                    ColourOf(editor.Tone), StringAlignment.Center);
                return line.Bottom;
            }
            float gap = painter.Units(GapUnits);
            float link = painter.WidthOf(undo) + painter.Units(2f);
            float words = Math.Min(painter.WidthOf(editor.Note)
                + painter.Units(1f), line.Width - gap - link);
            RectangleF note = new RectangleF(
                line.X + ((line.Width - words - gap - link) / 2),
                top, words, line.Height);
            painter.Text(editor.Note, note, ColourOf(editor.Tone));
            painter.Pill(undo, new RectangleF(note.Right + gap, top,
                link, line.Height), editor.Undo, PillKind.Link);
            return line.Bottom;
        }

        private static Color ColourOf(FriendNoteTone tone)
        {
            switch (tone)
            {
                case FriendNoteTone.Good:
                    return Theme.Good;
                case FriendNoteTone.Bad:
                    return Theme.Bad;
                default:
                    return Theme.Muted;
            }
        }
    }
}
