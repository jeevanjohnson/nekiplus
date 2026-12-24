using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

// The logo gets the player's colours each time neki reads it.
public static class LogoColourPatch
{
    private const string InsideKey = "NekiPlusLogoInside";
    private const string LettersKey = "NekiPlusLogoLetters";

    public static void Apply(Weaver weaver, LogoParts logo, RenderHooks hooks)
    {
        NekiSetting.AddText(weaver, InsideKey, string.Empty);
        NekiSetting.AddText(weaver, LettersKey, string.Empty);
        WovenMethod read = weaver.Into(logo.ReadPicture);
        foreach (Instruction end in read.Returns)
        {
            read.Before(end, Jumps.RunNewCode, new[]
            {
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Call, hooks.Method("Ui.LogoHost", "Paint")),
            });
        }
    }
}
