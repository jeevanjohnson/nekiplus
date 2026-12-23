using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Opens the friends page from the note under an empty friend ranking, and
// gives the page what it asks neki for.
public static class FriendsLinkPatch
{
    public const string LookUpName = "NekiPlusLookUpPlayer";
    public const string ProfileNamesName = "NekiPlusProfileNames";
    public const string EmptyLinkName = "NekiPlusLinkFriends";

    private const string OsuUserUrl = "https://osu.ppy.sh/api/v2/users/@{0}/{1}";

    public static void Apply(Weaver weaver, NekiHelpers helpers, SongSelectParts songSelect)
    {
        TextButtonParts parts = TextButtonParts.Find(weaver.Module);
        TypeDef home = helpers.Calls.DeclaringType;
        AddLookUp(weaver, home);
        AddProfileNames(weaver, home);
        AddEmptyLinks(weaver, parts, songSelect.SongSelect);
    }

    private static MethodDef NewMethod(string name, MethodSig signature)
    {
        return new MethodDefUser(name, signature,
            MethodAttributes.Assembly | MethodAttributes.Static | MethodAttributes.HideBySig);
    }

    private static void AddLookUp(Weaver weaver, TypeDef home)
    {
        TypeSig text = weaver.Module.CorLibTypes.String;
        MethodDef native = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(weaver.Module).Where(method =>
                method.IsStatic && ModuleSearch.LoadsString(method, OsuUserUrl)),
            "osu username lookup");
        weaver.Add(home, NewMethod(LookUpName, MethodSig.CreateStatic(text, text)), new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldstr, "osu"),
            Instruction.Create(OpCodes.Call, native),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static void AddProfileNames(Weaver weaver, TypeDef home)
    {
        TypeDef store = ModuleSearch.Single(
            weaver.Module.GetTypes().Where(type => type.Methods.Any(method =>
                method.HasBody && ModuleSearch.LoadsString(
                    method, "The profile in use cannot be deleted."))),
            "profile store");
        MethodDef names = ModuleSearch.Single(
            store.Methods.Where(method => method.IsStatic
                && method.MethodSig.Params.Count == 0
                && method.ReturnType.FullName ==
                    "System.Collections.Generic.List`1<System.String>"),
            "profile names");
        weaver.Add(home, NewMethod(ProfileNamesName, MethodSig.CreateStatic(names.ReturnType)), new[]
        {
            Instruction.Create(OpCodes.Call, names),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static void AddEmptyLinks(
        Weaver weaver, TextButtonParts parts, TypeDef songSelect)
    {
        MethodDef link = AddEmptyLink(weaver, parts, songSelect);
        foreach (MethodDef note in songSelect.Methods.Where(method =>
            method.Name == LeaderboardNotePatch.WhenEmptyName
            || method.Name == LeaderboardNotePatch.UnderRowsName))
        {
            WovenMethod code = weaver.Into(note);
            Instruction centered = code.Code.Last(instruction =>
                instruction.OpCode == OpCodes.Stfld);
            code.After(centered, Jumps.SkipNewCode, new[]
            {
                Instruction.Create(OpCodes.Dup),
                Instruction.Create(OpCodes.Ldloc, note.Body.Variables[0]),
                Instruction.Create(OpCodes.Call, link),
            });
        }
    }

    // Turns the note into a link only when it says there are no friends.
    private static MethodDef AddEmptyLink(
        Weaver weaver, TextButtonParts parts, TypeDef songSelect)
    {
        ModuleDefMD module = weaver.Module;
        ICorLibTypes types = module.CorLibTypes;
        IMethod equals = new MemberRefUser(module, "op_Equality",
            MethodSig.CreateStatic(types.Boolean, types.String, types.String),
            types.String.TypeDefOrRef);
        IMethod newHandler = new MemberRefUser(module, ".ctor",
            MethodSig.CreateInstance(types.Void, types.Object, types.IntPtr),
            parts.WhenClicked.MethodSig.Params[0].ToTypeDefOrRef());
        IMethod open = weaver.Runtime("Rendering.Ui.ClientHost", "OpenFriends");
        MethodDef link = NewMethod(EmptyLinkName, MethodSig.CreateStatic(
            types.Void, parts.NewText.DeclaringType.ToTypeSig(), types.String));
        Instruction done = Instruction.Create(OpCodes.Ret);
        return weaver.Add(songSelect, link, new[]
        {
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldstr, "No friends yet."),
            Instruction.Create(OpCodes.Call, equals),
            Instruction.Create(OpCodes.Brfalse, done),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldstr, "no friends yet. open friends"),
            Instruction.Create(OpCodes.Callvirt, parts.SetText),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Stfld, parts.Clickable),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Ldftn, open),
            Instruction.Create(OpCodes.Newobj, newHandler),
            Instruction.Create(OpCodes.Call, parts.WhenClicked),
            done,
        });
    }
}
