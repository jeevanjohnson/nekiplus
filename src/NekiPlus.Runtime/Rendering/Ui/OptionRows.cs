using System;
using System.Collections.Generic;
using System.Drawing;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    // Paints the settings of one card under each other.
    public sealed class OptionRows
    {
        private const float NameUnits = 10f;
        private const float PadUnits = 10f;
        private const float EdgeUnits = 7f;
        private const float LineUnits = 14f;
        private const float GapUnits = 8f;
        private const float ButtonUnits = 19f;
        private const float SwitchWidthUnits = 26f;
        private const float SwitchHeightUnits = 15f;
        private const float KnobEdgeUnits = 3f;
        private const string ResetText = "reset";

        private readonly LiveSettings live;
        private RectangleF left;
        private bool isFirst = true;

        public OptionRows(
            Painter paint, LiveSettings live, RectangleF card)
        {
            Paint = paint;
            this.live = live;
            card.Inflate(-paint.Units(PadUnits), 0);
            left = card;
        }

        public Painter Paint { get; }

        public RectangleF Next(float heightUnits)
        {
            RectangleF row = left;
            row.Height = Paint.Units(heightUnits);
            left.Y += row.Height;
            if (!isFirst)
            {
                Paint.Fill(new RectangleF(row.X, row.Y, row.Width,
                    Math.Max(1f, Paint.Units(0.5f))), Theme.Line);
            }
            isFirst = false;
            row.Inflate(0, -Paint.Units(EdgeUnits));
            return row;
        }

        public void Switch(
            float heightUnits, string name, string hint, string key)
        {
            RectangleF row = Next(heightUnits);
            RectangleF body = AtRight(row,
                Paint.Units(SwitchWidthUnits), SwitchHeightUnits);
            Paint.Press(row, _ => live.Flip(key));
            Name(row, body.Left, name, hint, key);
            bool isOn = live.Flag(key);
            bool isHot = Paint.IsHot(row);
            Paint.Box(body, isOn ? Theme.AccentGlass : Theme.Glass,
                EdgeOf(isOn, isHot), 99f);
            float edge = Paint.Units(KnobEdgeUnits);
            float knob = body.Height - (edge * 2);
            Paint.Dot(new RectangleF(
                isOn ? body.Right - edge - knob : body.Left + edge,
                body.Top + edge, knob, knob),
                isOn ? Theme.AccentHover : Theme.Muted);
        }

        public void Choice(float heightUnits, string name, string hint,
            string key, IReadOnlyList<string> names,
            int picked, Action<int> pick)
        {
            const float choiceUnits = 118f;
            RectangleF row = Next(heightUnits);
            RectangleF body = AtRight(
                row, Paint.Units(choiceUnits), ButtonUnits);
            Name(row, body.Left, name, hint, key);
            Paint.Segments(body, names, picked, pick);
        }

        public void Button(float heightUnits, string name, string hint,
            string? key, string button, Action press)
        {
            RectangleF row = Next(heightUnits);
            RectangleF body = AtRight(
                row, Paint.PillWidth(button), ButtonUnits);
            Name(row, body.Left, name, hint, key);
            Paint.Pill(button, body, press);
        }

        // A name, "reset" once the setting was changed, and its hint.
        public void Name(RectangleF row, float right, string name,
            string hint, string? key)
        {
            RectangleF place = row;
            place.Width = right - row.X - Paint.Units(GapUnits);
            if (hint.Length > 0)
            {
                place.Height = Paint.Units(LineUnits);
            }
            Paint.Text(name, place, Theme.Text, units: NameUnits);
            if (key != null && !live.IsUsual(key))
            {
                Reset(place, Paint.WidthOf(name, units: NameUnits), key);
            }
            if (hint.Length > 0)
            {
                place.Y = place.Bottom;
                Paint.Paragraph(hint, place, Theme.SoftText);
            }
        }

        private void Reset(RectangleF name, float nameWidth, string key)
        {
            float gap = Paint.Units(GapUnits / 2);
            Paint.Pill(ResetText, new RectangleF(
                name.X + nameWidth + gap, name.Y,
                Paint.WidthOf(ResetText) + (gap * 2), name.Height),
                () => live.Reset(key), PillKind.Link);
        }

        private RectangleF AtRight(
            RectangleF row, float width, float heightUnits)
        {
            float height = Paint.Units(heightUnits);
            return new RectangleF(row.Right - width,
                row.Y + ((row.Height - height) / 2), width, height);
        }

        private static Color EdgeOf(bool isOn, bool isHot)
        {
            return isOn
                ? isHot ? Theme.AccentHover : Theme.Accent
                : isHot ? Theme.Muted : Theme.LineHover;
        }
    }
}
