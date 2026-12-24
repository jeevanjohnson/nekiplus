using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch.Rendering;

// A click on the player's card asks which profile to open. neki's own hotkeys
// share the old click's code, so only the card is pointed somewhere else.
public static class ProfileMenuPatch
{
    public const string CardClickedName = "NekiPlusCardClicked";

    public static void Apply(Weaver weaver, ProfileCardParts card, RenderHooks hooks)
    {
        MethodDef clicked = AddCardClicked(weaver, card, hooks);
        weaver.Into(card.Setup).Rewrite(card.ClickChoice, OpCodes.Ldftn, clicked);
    }

    // Without the menu the click does what it always did.
    private static MethodDef AddCardClicked(
        Weaver weaver, ProfileCardParts card, RenderHooks hooks)
    {
        MethodDef old = card.OpenLocalProfile;
        MethodDef clicked = new MethodDefUser(
            CardClickedName, old.MethodSig.Clone(),
            MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig);
        Instruction done = Instruction.Create(OpCodes.Ret);
        return weaver.Add(old.DeclaringType, clicked, new[]
        {
            Instruction.Create(OpCodes.Call, hooks.Method("Ui.ClientHost", "OpensProfileMenu")),
            Instruction.Create(OpCodes.Brtrue, done),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, old),
            done,
        });
    }
}
