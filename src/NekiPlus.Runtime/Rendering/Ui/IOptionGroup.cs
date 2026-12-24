namespace NekiPlus.Runtime.Rendering.Ui
{
    // The settings on one card of the nekiplus tab.
    public interface IOptionGroup
    {
        string Title { get; }

        // What neki's search finds the card by.
        string Words { get; }

        float RowUnits { get; }

        // The card is painted again when this changes.
        string Shown { get; }

        void Paint(OptionRows rows);
    }
}
