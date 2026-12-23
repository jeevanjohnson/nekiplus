using System;
using System.Drawing;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // The buttons under the friends, or the question that has to be
    // answered first.
    public sealed class FriendsFoot
    {
        private const float GapUnits = 8f;

        private readonly FriendEditor editor;

        public FriendsFoot(FriendEditor editor)
        {
            this.editor = editor;
        }

        // Paints at the bottom of "place"; gives back where it starts.
        public float Paint(Painter painter, RectangleF place)
        {
            int friends = editor.Friends.Count;
            switch (editor.Step)
            {
                case FriendEditorStep.AskClear:
                    return PaintQuestion(painter, place,
                        FriendWords.AskClear(friends),
                        "remove all", PillKind.Danger);
                case FriendEditorStep.AskReplace:
                    return PaintQuestion(painter, place,
                        FriendWords.AskReplace(editor.Target,
                            editor.FriendsOf(editor.Target), friends),
                        "replace", PillKind.Picked);
                case FriendEditorStep.PickProfile:
                    return PaintPicking(painter, place);
                default:
                    return friends == 0
                        ? place.Bottom : PaintButtons(painter, place);
            }
        }

        private float PaintButtons(Painter painter, RectangleF place)
        {
            const string clone = "clone to profile…";
            RectangleF row = Row(painter, place);
            painter.Pill(clone, new RectangleF(row.X, row.Y,
                painter.PillWidth(clone), row.Height), editor.PickProfile);
            PillAtRight(painter, row, "clear all",
                editor.AskClear, PillKind.Danger);
            return Line(painter, row);
        }

        private float PaintPicking(Painter painter, RectangleF place)
        {
            RectangleF row = Row(painter, place);
            painter.Text("copy this list to a profile", row, Theme.Muted);
            PillAtRight(painter, row, "cancel", editor.Cancel);
            return Line(painter, row);
        }

        private float PaintQuestion(Painter painter, RectangleF place,
            string question, string yes, PillKind kind)
        {
            RectangleF row = Row(painter, place);
            float right = PillAtRight(
                painter, row, "cancel", editor.Cancel);
            PillAtRight(painter, RectangleF.FromLTRB(
                row.X, row.Y, right, row.Bottom),
                yes, editor.Confirm, kind);
            float height = painter.ParagraphHeight(question, row.Width);
            RectangleF words = new RectangleF(row.X,
                row.Y - painter.Units(GapUnits) - height,
                row.Width, height);
            painter.Paragraph(question, words, Theme.Text);
            return Line(painter, words);
        }

        // Gives back where the next button to the left can end.
        private static float PillAtRight(Painter painter, RectangleF row,
            string text, Action press, PillKind kind = PillKind.Plain)
        {
            float width = painter.PillWidth(text);
            painter.Pill(text, new RectangleF(row.Right - width,
                row.Y, width, row.Height), press, kind);
            return row.Right - width - painter.Units(GapUnits);
        }

        private static RectangleF Row(Painter painter, RectangleF place)
        {
            float height = painter.Units(Painter.PillUnits);
            return new RectangleF(place.X,
                place.Bottom - height, place.Width, height);
        }

        private static float Line(Painter painter, RectangleF under)
        {
            float top = under.Y - painter.Units(GapUnits);
            painter.Fill(new RectangleF(under.X, top,
                under.Width, painter.Units(0.5f)), Theme.Line);
            return top;
        }
    }
}
