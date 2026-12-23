using System;
using System.Collections.Generic;
using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The part of the friends page that scrolls: the friends, or the
    // profiles their list can be copied to.
    public sealed class FriendRows
    {
        private const float RowUnits = 24f;
        private const float StepUnits = 28f;
        private const float InsetUnits = 3.5f;
        private const float GapUnits = 7f;
        private const float BarUnits = 1.5f;
        private const float BarGapUnits = 5f;

        private readonly FriendEditor editor;
        private readonly ProfilePictures pictures;
        private float scrollUnits;

        public FriendRows(FriendEditor editor, ProfilePictures pictures)
        {
            this.editor = editor;
            this.pictures = pictures;
        }

        public void Scroll(int rows)
        {
            scrollUnits += rows * StepUnits;
        }

        public void ShowFirst()
        {
            scrollUnits = 0;
        }

        // Painting brings this back to the last row.
        public void ShowLast()
        {
            scrollUnits = float.MaxValue;
        }

        public void Paint(Painter painter, RectangleF room)
        {
            if (editor.Step == FriendEditorStep.PickProfile)
            {
                PaintAll(painter, room,
                    editor.OtherProfiles, PaintProfile);
                return;
            }
            List<Friend> friends = editor.Friends;
            if (friends.Count == 0)
            {
                PaintEmpty(painter, room);
                return;
            }
            PaintAll(painter, room, friends, PaintFriend);
        }

        private void PaintAll<T>(Painter painter, RectangleF room,
            List<T> items, Action<Painter, RectangleF, T> paint)
        {
            float step = painter.Units(StepUnits);
            float height = (items.Count * step)
                - painter.Units(StepUnits - RowUnits);
            float most = Math.Max(0, height - room.Height);
            scrollUnits = Math.Max(0,
                Math.Min(scrollUnits, most / painter.Units(1f)));
            float scroll = painter.Units(scrollUnits);
            painter.Within(room, () =>
            {
                for (int index = 0; index < items.Count; index++)
                {
                    RectangleF row = new RectangleF(room.X,
                        room.Y - scroll + (index * step),
                        room.Width, painter.Units(RowUnits));
                    if (row.IntersectsWith(room))
                    {
                        painter.Box(row, Theme.Glass, Theme.Line, 99f);
                        paint(painter, row, items[index]);
                    }
                }
            });
            if (most > 0)
            {
                PaintPosition(painter, room, scroll, height);
            }
        }

        private void PaintFriend(
            Painter painter, RectangleF row, Friend friend)
        {
            float inset = painter.Units(InsetUnits);
            float size = row.Height - (inset * 2);
            RectangleF mark = new RectangleF(
                row.X + inset, row.Y + inset, size, size);
            if (pictures.Of(friend.Id) is Bitmap picture)
            {
                painter.RoundPicture(mark, picture);
            }
            else
            {
                FriendMark.Paint(painter, mark, friend);
            }
            float right = Pill(painter, row, "remove",
                () => editor.Remove(friend), PillKind.Danger);
            painter.Text(friend.Name, RectangleF.FromLTRB(
                mark.Right + painter.Units(GapUnits), row.Y,
                right, row.Bottom), Theme.Text);
        }

        private void PaintProfile(
            Painter painter, RectangleF row, string profile)
        {
            float right = Pill(painter, row, "copy here",
                () => editor.CloneTo(profile), PillKind.Picked);
            string count = FriendWords.Count(editor.FriendsOf(profile));
            float width = painter.WidthOf(count) + painter.Units(1f);
            RectangleF side = new RectangleF(
                right - width, row.Y, width, row.Height);
            painter.Text(count, side, Theme.Muted, StringAlignment.Far);
            float gap = painter.Units(GapUnits);
            painter.Text(profile, RectangleF.FromLTRB(
                row.X + (gap * 1.5f), row.Y, side.X - gap, row.Bottom),
                Theme.Text);
        }

        // Gives back where the text beside it can end.
        private static float Pill(Painter painter, RectangleF row,
            string text, Action press, PillKind kind)
        {
            float inset = painter.Units(InsetUnits);
            float width = painter.PillWidth(text);
            RectangleF pill = new RectangleF(row.Right - inset - width,
                row.Y + inset, width, row.Height - (inset * 2));
            painter.Pill(text, pill, press, kind);
            return pill.X - painter.Units(GapUnits);
        }

        private static void PaintEmpty(Painter painter, RectangleF room)
        {
            float line = painter.Units(14f);
            RectangleF words = new RectangleF(room.X,
                room.Y + (room.Height / 2) - line, room.Width, line);
            painter.Text("no friends yet", words, Theme.Text,
                StringAlignment.Center, true, 11f);
            words.Y += line;
            painter.Text("add one by their osu! username", words,
                Theme.Muted, StringAlignment.Center);
        }

        private static void PaintPosition(Painter painter,
            RectangleF room, float scroll, float height)
        {
            painter.Fill(new RectangleF(
                room.Right + painter.Units(BarGapUnits),
                room.Y + (room.Height * scroll / height),
                painter.Units(BarUnits),
                room.Height * room.Height / height), Theme.AccentLine);
        }
    }
}
