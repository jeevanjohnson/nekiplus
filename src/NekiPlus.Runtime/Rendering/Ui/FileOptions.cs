using System;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class FileOptions : IOptionGroup
    {
        private const string Name = "file name";
        private const string Folder = "save to";
        private const float NameUnits = 78f;
        private const float FolderUnits = 42f;
        private const float LineUnits = 14f;
        private const float BoxUnits = 20f;
        private const float BoxPadUnits = 8f;

        private readonly GameControls game;
        private readonly HiddenTextBox name;

        public FileOptions(GameControls game, HiddenTextBox name)
        {
            this.game = game;
            this.name = name;
        }

        public string Title => "video files";

        public string Words =>
            Title + " " + Name + " " + Folder + " folder replay render";

        public float RowUnits => NameUnits + FolderUnits;

        public string Shown => name.Text + "|"
            + name.IsTyping + name.ShowsCaret
            + (name.IsTyping ? name.Caret : 0)
            + game.Settings.NamePattern + "|" + SaveFolder;

        private string SaveFolder => StartingChoices.SaveFolder(game);

        public void Paint(OptionRows rows)
        {
            PaintName(rows, rows.Paint);
            rows.Button(FolderUnits, Folder, ShortPath.Of(SaveFolder),
                LiveSettings.FolderKey, "change", () =>
                    FolderPicker.Ask(SaveFolder,
                        picked => game.Settings.Folder = picked));
        }

        private void PaintName(OptionRows rows, Painter paint)
        {
            RectangleF row = rows.Next(NameUnits);
            float line = paint.Units(LineUnits);
            float gap = paint.Units(2f);
            rows.Name(new RectangleF(row.X, row.Y, row.Width, line),
                row.Right, Name, string.Empty, LiveSettings.NameKey);
            RectangleF box = new RectangleF(row.X, row.Y + line + gap,
                row.Width, paint.Units(BoxUnits));
            PaintBox(paint, box);
            row.Y = box.Bottom + gap;
            paint.Paragraph("e.g. " + VideoName.Example.From(name.Text)
                + VideoName.Ending, row, Theme.Muted);
        }

        private void PaintBox(Painter paint, RectangleF box)
        {
            paint.Press(box, _ => name.StartTyping());
            Color still = paint.IsHot(box) ? Theme.LineHover : Theme.Line;
            paint.Box(box, Theme.Glass,
                name.IsTyping ? Theme.AccentLineHover : still, 99f);
            box.Inflate(-paint.Units(BoxPadUnits), 0);
            if (name.IsTyping)
            {
                PaintTyping(paint, box);
                return;
            }
            paint.Text(name.Text, box, Theme.Text);
        }

        // A long name slides left, so the caret always shows.
        private void PaintTyping(Painter paint, RectangleF box)
        {
            string text = name.Text;
            float caret = paint.WidthOf(text.Substring(
                0, Math.Min(name.Caret, text.Length)));
            RectangleF whole = box;
            whole.X -= Math.Max(0, caret - box.Width + paint.Units(1f));
            whole.Width = paint.WidthOf(text) + paint.Units(BoxPadUnits);
            paint.Within(box, () =>
            {
                paint.Text(text, whole, Theme.Text);
                if (name.ShowsCaret)
                {
                    float inset = paint.Units(4f);
                    paint.Fill(new RectangleF(whole.X + caret,
                        box.Y + inset, paint.Units(0.8f),
                        box.Height - (inset * 2)), Theme.Accent);
                }
            });
        }
    }
}
