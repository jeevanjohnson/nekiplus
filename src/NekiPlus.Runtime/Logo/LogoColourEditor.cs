using System;
using System.Drawing;

namespace NekiPlus.Runtime.Logo
{
    // Every step of picking the logo's colours. Knows no drawing.
    public sealed class LogoColourEditor
    {
        private readonly Action<LogoColours> show;
        private readonly Action<LogoColours> save;
        private readonly PickedColour inside;
        private readonly PickedColour letters;
        private LogoColours saved;

        public LogoColourEditor(LogoColours saved,
            Action<LogoColours> show, Action<LogoColours> save)
        {
            this.saved = saved;
            this.show = show;
            this.save = save;
            inside = new PickedColour(saved.Inside);
            letters = new PickedColour(saved.Letters);
        }

        public LogoPart Part { get; set; }

        public PickedColour Picked =>
            Part == LogoPart.Inside ? inside : letters;

        public LogoColours Colours =>
            new LogoColours(inside.Colour, letters.Colour);

        public void Move(double strength, double brightness)
        {
            Picked.Move(strength, brightness);
            show(Colours);
        }

        public void Turn(double hue)
        {
            Picked.Turn(hue);
            show(Colours);
        }

        public void Take(Color colour)
        {
            Picked.Take(colour);
            show(Colours);
        }

        public void Reset()
        {
            Take(LogoColours.Usual);
        }

        public void Save()
        {
            saved = Colours;
            save(saved);
        }

        public void Cancel()
        {
            Take(saved);
        }

        private void Take(LogoColours colours)
        {
            inside.Take(colours.Inside);
            letters.Take(colours.Letters);
            show(colours);
        }
    }
}
