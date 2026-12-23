namespace NekiPlus.Runtime.Rendering.Client
{
    // Parts neki only reads when a map starts, so the preview has to load
    // again before a change shows.
    public enum SlowPart
    {
        Shape,
        Keys,
        Scoreboard,
        Storyboard,
        Video,
        Mods,
        Skin,
        MapSkin,
        Cursor,
        Sliders,
        Effects,
        Gamma,
        HudParts,
        MapSounds,
    }
}
