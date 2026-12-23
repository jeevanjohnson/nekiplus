using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// A bool setting registered with neki's own config, so the game saves it in the player's config like any other option.
public sealed class NekiSetting
{
    public const string RankingByPpKey = "NekiPlusRankingByPp";
    public const string RankingFriendsKey = "NekiPlusRankingFriends";
    public const string ShowScoreOnPpBoardsKey = "NekiPlusShowScoreOnPpBoards";

    private const string NeighbourKey = "ProfileStatusRanked";

    private NekiSetting(FieldDef field, IMethod read, IMethod write)
    {
        Field = field;
        Read = read;
        Write = write;
    }

    public FieldDef Field { get; }

    public IMethod Read { get; }

    public IMethod Write { get; }

    public static NekiSetting Add(Weaver weaver, string key, bool startsOn)
    {
        MethodDef setup = FindSetup(weaver.Module);
        WovenMethod code = weaver.Into(setup);
        Instruction neighbour = FindNeighbour(code);
        Instruction made = code.Next(code.Next(neighbour));
        Instruction stored = code.Next(made);
        FieldDef neighbourField = (FieldDef)stored.Operand;
        TypeDef settingType = neighbourField.FieldType.ToTypeDefOrRef().ResolveTypeDefThrow();

        FieldDef field = new FieldDefUser(
            key,
            new FieldSig(neighbourField.FieldType),
            FieldAttributes.Assembly | FieldAttributes.Static);
        neighbourField.DeclaringType.Fields.Add(field);

        code.After(stored, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldstr, key),
            Instruction.Create(startsOn ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Call, (IMethod)made.Operand),
            Instruction.Create(OpCodes.Stsfld, field),
        });

        return new NekiSetting(field, FindRead(settingType), FindWrite(settingType));
    }

    public static void AddText(Weaver weaver, string key, string startsAs)
    {
        MethodDef setup = FindSetup(weaver.Module);
        MethodDef makeSetting = ModuleSearch.Single(
            setup.DeclaringType.Methods.Where(method => method.IsStatic
                && method.MethodSig.Params.Count == 2
                && method.MethodSig.Params.All(parameter => parameter.ElementType == ElementType.String)
                && method.ReturnType is GenericInstSig),
            "text setting maker");
        WovenMethod code = weaver.Into(setup);
        code.Before(FindNeighbour(code), Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldstr, key),
            Instruction.Create(OpCodes.Ldstr, startsAs),
            Instruction.Create(OpCodes.Call, makeSetting),
            Instruction.Create(OpCodes.Pop),
        });
    }

    private static MethodDef FindSetup(ModuleDefMD module)
    {
        return ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).Where(method => ModuleSearch.LoadsString(method, NeighbourKey)),
            "settings setup");
    }

    private static Instruction FindNeighbour(WovenMethod setup)
    {
        return setup.Place($"setting '{NeighbourKey}'", instruction =>
            instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == NeighbourKey);
    }

    private static IMethod FindRead(TypeDef settingType)
    {
        IEnumerable<MethodDef> candidates = settingType.Methods
            .Where(method => method.IsStatic && method.Name == "op_Implicit")
            .Where(method => method.ReturnType.ElementType == ElementType.Boolean);
        return ModuleSearch.Single(candidates, "setting read");
    }

    private static IMethod FindWrite(TypeDef settingType)
    {
        IEnumerable<MethodDef> candidates = settingType.Methods
            .Where(method => !method.IsStatic && !method.IsConstructor)
            .Where(method => method.ReturnType.ElementType == ElementType.Void)
            .Where(method => method.MethodSig.Params.Count == 1
                && method.MethodSig.Params[0].ElementType == ElementType.Boolean);
        return ModuleSearch.Single(candidates, "setting write");
    }
}
