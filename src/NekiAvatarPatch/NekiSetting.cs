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

    public static NekiSetting Add(ModuleDefMD module, string key, bool startsOn)
    {
        MethodDef setup = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).Where(method => ModuleSearch.LoadsString(method, NeighbourKey)),
            "settings setup");
        IList<Instruction> body = setup.Body.Instructions;
        int neighbour = body.IndexOf(body.First(instruction =>
            instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == NeighbourKey));
        IMethod makeSetting = (IMethod)body[neighbour + 2].Operand;
        FieldDef neighbourField = (FieldDef)body[neighbour + 3].Operand;
        TypeDef settingType = neighbourField.FieldType.ToTypeDefOrRef().ResolveTypeDefThrow();

        FieldDef field = new FieldDefUser(
            key,
            new FieldSig(neighbourField.FieldType),
            FieldAttributes.Assembly | FieldAttributes.Static);
        neighbourField.DeclaringType.Fields.Add(field);

        Instruction[] create =
        {
            Instruction.Create(OpCodes.Ldstr, key),
            Instruction.Create(startsOn ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Call, makeSetting),
            Instruction.Create(OpCodes.Stsfld, field),
        };
        for (int index = 0; index < create.Length; index++)
        {
            body.Insert(neighbour + 4 + index, create[index]);
        }

        return new NekiSetting(field, FindRead(settingType), FindWrite(settingType));
    }

    public static void AddText(ModuleDefMD module, string key, string startsAs)
    {
        MethodDef setup = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module).Where(method => ModuleSearch.LoadsString(method, NeighbourKey)),
            "settings setup");
        MethodDef makeSetting = ModuleSearch.Single(
            setup.DeclaringType.Methods.Where(method => method.IsStatic
                && method.MethodSig.Params.Count == 2
                && method.MethodSig.Params.All(parameter => parameter.ElementType == ElementType.String)
                && method.ReturnType is GenericInstSig),
            "text setting maker");
        IList<Instruction> body = setup.Body.Instructions;
        Instruction neighbour = body.First(instruction =>
            instruction.OpCode == OpCodes.Ldstr && (string)instruction.Operand == NeighbourKey);
        RankingDropdownPatch.InsertBefore(body, neighbour, new[]
        {
            Instruction.Create(OpCodes.Ldstr, key),
            Instruction.Create(OpCodes.Ldstr, startsAs),
            Instruction.Create(OpCodes.Call, makeSetting),
            Instruction.Create(OpCodes.Pop),
        });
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
