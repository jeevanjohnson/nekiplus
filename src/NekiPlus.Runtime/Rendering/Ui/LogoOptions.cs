using System;

namespace NekiPlus.Runtime.Rendering.Ui
{
    public sealed class LogoOptions : IOptionGroup
    {
        private const string Colours = "logo colours";
        private const string Hint = "the inside and the letters.";

        private readonly Action openColours;

        public LogoOptions(Action openColours)
        {
            this.openColours = openColours;
        }

        public string Title => "logo";

        public string Words => Colours + " " + Hint + " colors";

        public float RowUnits => 42f;

        public string Shown => string.Empty;

        public void Paint(OptionRows rows)
        {
            rows.Button(RowUnits, Colours, Hint, null,
                "change", openColours);
        }
    }
}
