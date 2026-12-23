namespace NekiPlus.Runtime.Rendering.Client
{
    // One of neki's own on and off settings that changes how a play looks.
    public sealed class GameSwitch
    {
        public GameSwitch(
            string key, string name, SlowPart part, string needs = "")
        {
            Key = key;
            Name = name;
            Part = part;
            Needs = needs;
        }

        // Its name in neki's config.
        public string Key { get; }

        public string Name { get; }

        public SlowPart Part { get; }

        // The switch without which this one does nothing.
        public string Needs { get; }
    }
}
