using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Tells the waiting launcher that neki's main menu is open.
public static class MenuOpenPatch
{
    public const string Signal = "nekiplus-menu-open";

    private const string MenuSound = "bgm_welcome_circles";

    public static void Apply(Weaver weaver)
    {
        IMethod send = weaver.Runtime("LaunchSignal", "Send");
        weaver.Into(FindMenuStart(weaver.Module)).AtStart(new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldstr, Signal),
            Instruction.Create(OpCodes.Call, send),
        });
    }

    public static MethodDef FindMenuStart(ModuleDefMD module)
    {
        IEnumerable<MethodDef> candidates = ModuleSearch.MethodsWithBodies(module)
            .Where(method => method.Name == "Initialize")
            .Where(method => ModuleSearch.LoadsString(method, MenuSound));
        return ModuleSearch.Single(candidates, "main menu start");
    }
}
