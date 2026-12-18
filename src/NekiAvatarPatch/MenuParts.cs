using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// The second ranking menu's fields, and the pieces of neki's own menu setup it copies.
public sealed class MenuParts
{
    private const string FullyOfflineName = "get_FullyOffline";
    private const string SetValueName = "SetValue";
    private const int CreationBefore = 10;
    private const int CreationAfter = 14;

    public required FieldDef SortMenu { get; init; }
    public required FieldDef PpEntriesShown { get; init; }
    public required FieldDef FilledScope { get; init; }
    public required FieldDef FriendsShown { get; init; }
    public required IMethod FullyOffline { get; init; }
    public required IMethod RankingSettingSet { get; init; }

    public static MenuParts Add(ModuleDefMD module, SongSelectParts songSelect)
    {
        TypeDef type = songSelect.SongSelect;
        IList<Instruction> setup = songSelect.Setup.Body.Instructions;
        MenuParts parts = new MenuParts
        {
            SortMenu = AddField(type, "NekiPlusSortMenu", songSelect.RankingDropdown.FieldType),
            PpEntriesShown = AddField(type, "NekiPlusPpEntriesShown", module.CorLibTypes.Boolean),
            FilledScope = AddField(type, "NekiPlusFilledScope", module.CorLibTypes.Int32),
            FriendsShown = AddField(type, "NekiPlusFriendsShown", module.CorLibTypes.Boolean),
            FullyOffline = FindCall(setup, method => method.Name == FullyOfflineName, "fully offline check"),
            RankingSettingSet = FindCall(
                setup,
                method => method.Name == SetValueName
                    && method.DeclaringType.FullName == songSelect.RankingSetting.FieldSig.Type.FullName,
                "ranking setting write"),
        };
        return parts;
    }

    // neki makes its menu, then sets its text colour and size: the copy covers all three.
    public static List<Instruction> NekiMenuCreation(IList<Instruction> setup, IField nekiMenu)
    {
        int stored = ModuleSearch.Single(
            Enumerable.Range(0, setup.Count)
                .Where(index => setup[index].OpCode == OpCodes.Stfld)
                .Where(index => setup[index - 1].OpCode == OpCodes.Newobj)
                .Where(index => ((IField)setup[index].Operand).FullName == nekiMenu.FullName),
            "ranking menu creation");
        List<Instruction> creation = setup.Skip(stored - CreationBefore).Take(CreationBefore + CreationAfter + 1).ToList();
        bool shapeKnown = creation[0].OpCode == OpCodes.Ldarg_0
            && creation[creation.Count - 1].OpCode == OpCodes.Callvirt
            && creation[creation.Count - 2].OpCode == OpCodes.Ldc_R4;
        return shapeKnown ? creation : throw new PatchException("The ranking menu creation has an unknown shape.");
    }

    public Instruction PickHandlerRegistered(IList<Instruction> setup, MethodDef handler)
    {
        int index = ModuleSearch.Single(
            Enumerable.Range(0, setup.Count - 2).Where(index => setup[index].OpCode == OpCodes.Ldftn
                && setup[index].Operand == handler),
            "ranking pick handler registration");
        return setup[index + 2];
    }

    public IMethod NewEventHandler(IList<Instruction> setup, Instruction registered)
    {
        return (IMethod)setup[setup.IndexOf(registered) - 1].Operand;
    }

    private static FieldDef AddField(TypeDef type, string name, TypeSig fieldType)
    {
        FieldDef field = new FieldDefUser(name, new FieldSig(fieldType), FieldAttributes.Private);
        type.Fields.Add(field);
        return field;
    }

    private static IMethod FindCall(IList<Instruction> body, Func<IMethod, bool> shape, string description)
    {
        IEnumerable<IMethod> matches = body
            .Where(instruction => instruction.OpCode == OpCodes.Call || instruction.OpCode == OpCodes.Callvirt)
            .Select(instruction => instruction.Operand)
            .OfType<IMethod>()
            .Where(shape)
            .GroupBy(method => method.FullName)
            .Select(group => group.First());
        return ModuleSearch.Single(matches, description);
    }
}
