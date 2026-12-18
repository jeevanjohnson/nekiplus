using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

public static class PpOrderPatch
{
    public const string NoteName = "NekiPlusAddPpNote";

    private const float NoteSize = 10f;
    private const float NoteLeft = 58f;
    private const float NoteGap = 6f;
    private const float NoteRoom = 30f;
    private const float NoteDepth = 0.4f;
    private const byte NoteGrey = 170;
    private const byte Opaque = 255;

    public static Instruction Apply(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting setting,
        FieldDef ppByScoreId)
    {
        IList<Instruction> refresh = songSelect.Refresh.Body.Instructions;
        Instruction stored = refresh[leaderboard.ScoresStored];
        Instruction resized = refresh[leaderboard.ListResized];
        MethodDef addNote = AddNote(module, runtime, songSelect, leaderboard, setting);
        List<Instruction> arrange = Arrange(runtime, songSelect, leaderboard, setting, ppByScoreId);

        RankingDropdownPatch.InsertAfter(refresh, stored, arrange);
        RankingDropdownPatch.InsertAfter(refresh, resized, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, addNote),
        });
        return arrange[arrange.Count - 1];
    }

    // The leaderboard draws from its shown list, so the pp order goes there and neki's own list keeps score order.
    private static List<Instruction> Arrange(
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting setting,
        FieldDef ppByScoreId)
    {
        IMethod arrange = RuntimeCalls.ForType(runtime.PpOrderArrange, leaderboard.ScoreType);
        List<Instruction> instructions = new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownScores),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownPp),
            Instruction.Create(OpCodes.Ldsfld, ppByScoreId),
        };
        instructions.AddRange(PpOrderInputs(songSelect, leaderboard, setting));
        instructions.Add(Instruction.Create(OpCodes.Call, arrange));
        instructions.Add(Instruction.Create(OpCodes.Stfld, leaderboard.ShownScores));
        return instructions;
    }

    public static List<Instruction> PpOrderInputs(
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting setting)
    {
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldsfld, setting.Field),
            Instruction.Create(OpCodes.Call, setting.Read),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
        };
    }

    private static MethodDef AddNote(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting setting)
    {
        MethodSig signature = MethodSig.CreateInstance(module.CorLibTypes.Void);
        MethodDef note = new MethodDefUser(NoteName, signature, MethodAttributes.Private | MethodAttributes.HideBySig)
        {
            Body = new CilBody { InitLocals = true },
        };
        Local listBottom = new Local(module.CorLibTypes.Single);
        note.Body.Variables.Add(listBottom);
        Instruction done = Instruction.Create(OpCodes.Ret);
        IMethod listCount = ListCount(module, leaderboard);
        IMethod vectorZero = VectorZero(leaderboard);

        List<Instruction> body = PpOrderInputs(songSelect, leaderboard, setting);
        body.AddRange(new[]
        {
            Instruction.Create(OpCodes.Call, runtime.PpOrderApplies),
            Instruction.Create(OpCodes.Brfalse, done),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownScores),
            Instruction.Create(OpCodes.Callvirt, listCount),
            Instruction.CreateLdcI4(LeaderboardParts.RowHeight),
            Instruction.Create(OpCodes.Mul),
            Instruction.Create(OpCodes.Conv_R4),
            Instruction.Create(OpCodes.Stloc, listBottom),

            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ScrollList),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ScrollContent),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownScores),
            Instruction.Create(OpCodes.Callvirt, listCount),
            Instruction.Create(OpCodes.Call, runtime.PpOrderNote),
            Instruction.Create(OpCodes.Ldc_R4, NoteSize),
            Instruction.Create(OpCodes.Ldc_R4, NoteLeft),
            Instruction.Create(OpCodes.Ldloc, listBottom),
            Instruction.Create(OpCodes.Ldc_R4, NoteGap),
            Instruction.Create(OpCodes.Add),
            Instruction.Create(OpCodes.Newobj, leaderboard.NewVector),
            Instruction.Create(OpCodes.Call, vectorZero),
            Instruction.Create(OpCodes.Ldc_R4, NoteDepth),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.CreateLdcI4(NoteGrey),
            Instruction.CreateLdcI4(NoteGrey),
            Instruction.CreateLdcI4(NoteGrey),
            Instruction.CreateLdcI4(Opaque),
            Instruction.Create(OpCodes.Newobj, leaderboard.NewColor),
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Newobj, leaderboard.NewText),
            Instruction.Create(OpCodes.Callvirt, leaderboard.AddToContent),

            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ScrollList),
            Instruction.Create(OpCodes.Ldc_R4, LeaderboardParts.ListWidth),
            Instruction.Create(OpCodes.Ldloc, listBottom),
            Instruction.Create(OpCodes.Ldc_R4, NoteRoom),
            Instruction.Create(OpCodes.Add),
            Instruction.Create(OpCodes.Newobj, leaderboard.NewVector),
            Instruction.Create(OpCodes.Callvirt, leaderboard.ResizeScroll),
            done,
        });
        foreach (Instruction instruction in body)
        {
            note.Body.Instructions.Add(instruction);
        }
        songSelect.SongSelect.Methods.Add(note);
        return note;
    }

    private static IMethod ListCount(ModuleDefMD module, LeaderboardParts leaderboard)
    {
        ITypeDefOrRef listType = leaderboard.ShownScores.FieldType.ToTypeDefOrRef();
        MethodSig signature = MethodSig.CreateInstance(module.CorLibTypes.Int32);
        return new MemberRefUser(module, "get_Count", signature, listType);
    }

    private static IMethod VectorZero(LeaderboardParts leaderboard)
    {
        TypeDef vector = leaderboard.NewVector.DeclaringType.ResolveTypeDefThrow();
        return ModuleSearch.Single(
            vector.Methods.Where(method => method.IsStatic && method.Name == "get_Zero"),
            "vector zero");
    }
}
