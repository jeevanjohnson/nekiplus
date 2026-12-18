using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public sealed class SongSelectParts
{
    private const string LocalPpLabel = "Local Ranking (pp)";

    public required TypeDef SongSelect { get; init; }
    public required MethodDef Setup { get; init; }
    public required MethodDef Refresh { get; init; }
    public required MethodDef OnRankingPicked { get; init; }
    public required FieldDef RankingDropdown { get; init; }
    public required IMethod DropdownAdd { get; init; }
    public required IMethod DropdownSelect { get; init; }
    public required IMethod DropdownClear { get; init; }
    public required IField DropdownPick { get; init; }
    public required IField RankingSetting { get; init; }
    public required IMethod RankingSettingGet { get; init; }
    public required ITypeDefOrRef RankingEnum { get; init; }
    public required int FillStart { get; init; }
    public required int FillEnd { get; init; }
    public required int TopAdded { get; init; }
    public required int SelectedModsAdded { get; init; }
    public required int ShownRankingRead { get; init; }

    public static SongSelectParts Find(ModuleDefMD module)
    {
        MethodDef setup = ModuleSearch.Single(
            ModuleSearch.MethodsWithBodies(module)
                .Where(method => ModuleSearch.LoadsString(method, LocalPpLabel)),
            "song select setup");
        IList<Instruction> body = setup.Body.Instructions;
        int localPpLabel = IndexOfString(body, LocalPpLabel);

        FieldDef dropdown = (FieldDef)body[localPpLabel - 1].Operand;
        IMethod add = (IMethod)body[localPpLabel + 3].Operand;
        int select = IndexOfDropdownSelect(body, localPpLabel);
        IMethod selectMethod = (IMethod)body[select].Operand;
        IField setting = (IField)body[select - 4].Operand;
        IMethod settingGet = (IMethod)body[select - 3].Operand;
        ITypeDefOrRef rankingEnum = (ITypeDefOrRef)body[select - 2].Operand;
        MethodDef picked = FindPickHandler(body, select);

        return new SongSelectParts
        {
            SongSelect = setup.DeclaringType,
            Setup = setup,
            Refresh = FindRefresh(setup.DeclaringType),
            OnRankingPicked = picked,
            RankingDropdown = dropdown,
            DropdownAdd = add,
            DropdownSelect = selectMethod,
            DropdownClear = FindDropdownClear(dropdown, PickField(picked)),
            DropdownPick = PickField(picked),
            RankingSetting = setting,
            RankingSettingGet = settingGet,
            RankingEnum = rankingEnum,
            FillStart = FindFillStart(body, dropdown, localPpLabel),
            FillEnd = select + 1,
            TopAdded = IndexOfAddedRanking(body, add, rankingEnum, OnlineRanking.Top),
            SelectedModsAdded = IndexOfAddedRanking(body, add, rankingEnum, OnlineRanking.SelectedMods),
            ShownRankingRead = select - 3,
        };
    }

    private static int IndexOfString(IList<Instruction> body, string text)
    {
        for (int index = 0; index < body.Count; index++)
        {
            if (body[index].OpCode == OpCodes.Ldstr && (string)body[index].Operand == text)
            {
                return index;
            }
        }
        throw new PatchException($"'{text}' was not found.");
    }

    private static int IndexOfDropdownSelect(IList<Instruction> body, int from)
    {
        for (int index = from; index < body.Count; index++)
        {
            if (IsDropdownSelect(body[index]))
            {
                return index;
            }
        }
        throw new PatchException("The ranking dropdown selection was not found.");
    }

    private static bool IsDropdownSelect(Instruction instruction)
    {
        if (instruction.OpCode != OpCodes.Callvirt || instruction.Operand is not IMethod method)
        {
            return false;
        }
        IList<TypeSig> parameters = method.MethodSig.Params;
        return method.MethodSig.RetType.ElementType == ElementType.Boolean
            && parameters.Count == 2
            && parameters[0].ElementType == ElementType.Object
            && parameters[1].ElementType == ElementType.Boolean;
    }

    // The fill starts at the "Local Ranking" entry, two entries before "Local Ranking (pp)".
    private static int FindFillStart(IList<Instruction> body, FieldDef dropdown, int localPpLabel)
    {
        int localPpStart = localPpLabel - 2;
        for (int index = localPpStart - 1; index > 0; index--)
        {
            bool loadsDropdown = body[index].OpCode == OpCodes.Ldarg_0
                && body[index + 1].OpCode == OpCodes.Ldfld
                && body[index + 1].Operand == dropdown;
            if (loadsDropdown)
            {
                return index;
            }
        }
        throw new PatchException("The start of the ranking dropdown fill was not found.");
    }

    private static int IndexOfAddedRanking(IList<Instruction> body, IMethod add, ITypeDefOrRef rankingEnum, int value)
    {
        IEnumerable<int> matches = Enumerable.Range(2, body.Count - 3)
            .Where(index => body[index].OpCode == OpCodes.Callvirt && body[index].Operand == add)
            .Where(index => body[index - 1].OpCode == OpCodes.Box && body[index - 1].Operand == rankingEnum)
            .Where(index => body[index - 2].IsLdcI4() && body[index - 2].GetLdcI4Value() == value)
            .Select(index => index + 1);
        return ModuleSearch.Single(matches, $"dropdown entry {value}");
    }

    private static MethodDef FindPickHandler(IList<Instruction> body, int select)
    {
        Instruction? handler = body.Skip(select)
            .Take(8)
            .FirstOrDefault(instruction => instruction.OpCode == OpCodes.Ldftn);
        return (handler?.Operand as MethodDef)
            ?? throw new PatchException("The ranking pick handler was not found.");
    }

    private static IField PickField(MethodDef picked)
    {
        Instruction? unbox = picked.Body.Instructions
            .FirstOrDefault(instruction => instruction.OpCode == OpCodes.Unbox_Any);
        int index = unbox == null ? -1 : picked.Body.Instructions.IndexOf(unbox);
        return (index > 0 ? picked.Body.Instructions[index - 1].Operand as IField : null)
            ?? throw new PatchException("The dropdown's picked value was not found.");
    }

    private static IMethod FindDropdownClear(FieldDef dropdown, IField pick)
    {
        TypeDef dropdownType = dropdown.FieldType.ToTypeDefOrRef().ResolveTypeDefThrow();
        IEnumerable<MethodDef> candidates = dropdownType.Methods
            .Where(method => method.HasBody && !method.IsStatic && !method.IsConstructor)
            .Where(method => method.MethodSig.Params.Count == 0)
            .Where(method => method.ReturnType.ElementType == ElementType.Void)
            .Where(method => StoresNull(method, pick))
            .Where(method => method.Body.Instructions.Any(IsDispose));
        return ModuleSearch.Single(candidates, "dropdown clear");
    }

    private static bool StoresNull(MethodDef method, IField field)
    {
        IList<Instruction> body = method.Body.Instructions;
        return Enumerable.Range(1, Math.Max(0, body.Count - 1))
            .Any(index => body[index].OpCode == OpCodes.Stfld
                && body[index].Operand is IField stored
                && stored.FullName == field.FullName
                && body[index - 1].OpCode == OpCodes.Ldnull);
    }

    private static bool IsDispose(Instruction instruction)
    {
        return instruction.Operand is IMethod method && method.Name == "Dispose";
    }

    private static MethodDef FindRefresh(TypeDef songSelect)
    {
        IEnumerable<MethodDef> candidates = songSelect.Methods
            .Where(method => method.HasBody && !method.IsStatic)
            .Where(method => LeaderboardParts.StoredOnlineScores(method) != null);
        return ModuleSearch.Single(candidates, "leaderboard refresh");
    }
}

public static class OnlineRanking
{
    public const int Top = 1;
    public const int SelectedMods = 2;
}
