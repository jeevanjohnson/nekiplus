using System;
using System.Drawing;
using System.Windows.Forms;
using NekiPlus.Runtime.Rendering.Audio;
using NekiPlus.Runtime.Rendering.Client;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class SoundTab : IPanelTab
    {
        private const int Knobs = 4;
        private const float KnobUnits = 54f;
        private const string SetWords = "set to −14 LUFS";

        private readonly Studio studio;
        private readonly SoundView view;
        private readonly Action repaint;

        public SoundTab(Studio studio, Action repaint)
        {
            this.studio = studio;
            this.repaint = repaint;
            view = new SoundView(studio);
        }

        public string Name => "sound";

        private RenderChoices Choices => studio.Choices;

        public void Paint(PanelRows rows)
        {
            RectangleF row = rows.Next(KnobUnits);
            Knob(rows.Painter, row, 0, "master", Choices.MasterPercent,
                (choices, percent) => choices.MasterPercent = percent);
            Knob(rows.Painter, row, 1, "music", Choices.MusicPercent,
                (choices, percent) => choices.MusicPercent = percent);
            Knob(rows.Painter, row, 2, "hits", Choices.HitsoundPercent,
                (choices, percent) => choices.HitsoundPercent = percent);
            Knob(rows.Painter, row, 3, "effects", Choices.EffectsPercent,
                (choices, percent) => choices.EffectsPercent = percent);
            rows.Gap();
            rows.Note("effects: the nightcore beat and other sounds that"
                + " are not hits.");
            rows.Gap(8f);
            view.Place(rows.Next(SoundView.HeightUnits));
            rows.Gap();
            rows.Chips(new[]
            {
                new Chip(SetWords, PillKind.Plain, () =>
                {
                    studio.SetLoudness(SoundReading.UsualLufs);
                    repaint();
                }),
            });
            rows.Label("hitsounds from");
            rows.Gap(2f);
            rows.Segments(new[] { "skin", "map" },
                Choices.UsesMapSounds ? 1 : 0, index => Change(
                    choices => choices.UsesMapSounds = index == 1));
        }

        public void Draw(Stage stage, float unit)
        {
            view.Draw(stage, unit);
        }

        public bool KeyDown(Keys key)
        {
            return false;
        }

        public void Leave()
        {
        }

        public void Dispose()
        {
            view.Dispose();
        }

        private void Knob(Painter painter, RectangleF row, int index,
            string name, int percent, Action<RenderChoices, int> set)
        {
            float width = row.Width / Knobs;
            painter.Knob(name, new RectangleF(row.X + (index * width),
                row.Y, width, row.Height), percent,
                wanted => Change(choices => set(choices, wanted)));
        }

        private void Change(Action<RenderChoices> change)
        {
            studio.Change(change, false);
            repaint();
        }
    }
}
