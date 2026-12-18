using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// A grey line under the rows (the pp note, or a friend ranking's progress),
// or in neki's "no scores" spot when there are no rows.
public static class LeaderboardNotePatch
{
    public const string UnderRowsName = "NekiPlusAddNote";
    public const string WhenEmptyName = "NekiPlusAddEmptyNote";

    private const float NoteSize = 10f;
    private const float NoteCenter = 134f;
    private const float NoteGap = 6f;
    private const float NoteRoom = 30f;
    private const float NoteDepth = 0.4f;
    private const float EmptyNoteTop = 140f;
    private const byte NoteGrey = 170;
    private const byte Opaque = 255;

    public static void Apply(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        RowParts row,
        OnlineFetchParts fetch,
        NekiSetting rankingByPp,
        NekiSetting rankingFriends)
    {
        IList<Instruction> refresh = songSelect.Refresh.Body.Instructions;
        Instruction resized = refresh[leaderboard.ListResized];
        Instruction emptied = FindEmptied(refresh, leaderboard);
        MethodDef underRows = AddUnderRows(module, runtime, songSelect, leaderboard, fetch, rankingByPp, rankingFriends);
        MethodDef whenEmpty = AddWhenEmpty(module, runtime, songSelect, leaderboard, row, fetch, rankingFriends);

        RankingDropdownPatch.InsertAfter(refresh, resized, CallOnThis(underRows));
        RankingDropdownPatch.InsertAfter(refresh, emptied, CallOnThis(whenEmpty));
    }

    private static Instruction[] CallOnThis(MethodDef method)
    {
        return new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, method),
        };
    }

    // With no rows neki shrinks the list to nothing: list.Resize(Vector.Zero).
    private static Instruction FindEmptied(IList<Instruction> refresh, LeaderboardParts leaderboard)
    {
        IEnumerable<Instruction> matches = Enumerable.Range(1, refresh.Count - 1)
            .Where(index => refresh[index].Operand == leaderboard.ResizeScroll)
            .Where(index => refresh[index - 1].Operand is IMethod { Name.String: "get_Zero" })
            .Select(index => refresh[index]);
        return ModuleSearch.Single(matches, "leaderboard emptied");
    }

    private static MethodDef NewNoteMethod(ModuleDefMD module, string name, out Local note)
    {
        MethodSig signature = MethodSig.CreateInstance(module.CorLibTypes.Void);
        MethodDef method = new MethodDefUser(name, signature, MethodAttributes.Private | MethodAttributes.HideBySig)
        {
            Body = new CilBody { InitLocals = true },
        };
        note = new Local(module.CorLibTypes.String);
        method.Body.Variables.Add(note);
        return method;
    }

    private static MethodDef AddUnderRows(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        OnlineFetchParts fetch,
        NekiSetting rankingByPp,
        NekiSetting rankingFriends)
    {
        MethodDef method = NewNoteMethod(module, UnderRowsName, out Local note);
        Local listBottom = new Local(module.CorLibTypes.Single);
        method.Body.Variables.Add(listBottom);
        Instruction done = Instruction.Create(OpCodes.Ret);
        IMethod listCount = ListCount(module, leaderboard);

        List<Instruction> body = new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldsfld, rankingFriends.Field),
            Instruction.Create(OpCodes.Call, rankingFriends.Read),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, fetch.BeatmapIdOfMap),
            Instruction.Create(OpCodes.Ldsfld, rankingByPp.Field),
            Instruction.Create(OpCodes.Call, rankingByPp.Read),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, leaderboard.ShownScores),
            Instruction.Create(OpCodes.Callvirt, listCount),
            Instruction.Create(OpCodes.Call, runtime.NoteUnderRows),
            Instruction.Create(OpCodes.Stloc, note),
            Instruction.Create(OpCodes.Ldloc, note),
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
            Instruction.Create(OpCodes.Ldloc, note),
            Instruction.Create(OpCodes.Ldc_R4, NoteSize),
            Instruction.Create(OpCodes.Ldc_R4, NoteCenter),
            Instruction.Create(OpCodes.Ldloc, listBottom),
            Instruction.Create(OpCodes.Ldc_R4, NoteGap),
            Instruction.Create(OpCodes.Add),
        };
        body.AddRange(NewNoteText(leaderboard));
        body.AddRange(new[]
        {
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
        return AddTo(songSelect, method, body);
    }

    // The note joins the personal best's sprites, which neki shows and clears on every refresh.
    private static MethodDef AddWhenEmpty(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        RowParts row,
        OnlineFetchParts fetch,
        NekiSetting rankingFriends)
    {
        MethodDef method = NewNoteMethod(module, WhenEmptyName, out Local note);
        Instruction done = Instruction.Create(OpCodes.Ret);
        FieldDef bestSprites = BestSprites(songSelect, row);

        List<Instruction> body = new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldsfld, rankingFriends.Field),
            Instruction.Create(OpCodes.Call, rankingFriends.Read),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, fetch.BeatmapIdOfMap),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Call, runtime.NoteWhenEmpty),
            Instruction.Create(OpCodes.Stloc, note),
            Instruction.Create(OpCodes.Ldloc, note),
            Instruction.Create(OpCodes.Brfalse, done),

            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, bestSprites),
            Instruction.Create(OpCodes.Ldloc, note),
            Instruction.Create(OpCodes.Ldc_R4, NoteSize),
            Instruction.Create(OpCodes.Ldc_R4, NoteCenter),
            Instruction.Create(OpCodes.Ldc_R4, EmptyNoteTop),
        };
        body.AddRange(NewNoteText(leaderboard));
        body.Add(Instruction.Create(OpCodes.Callvirt, ListAdd(module, bestSprites)));
        body.Add(done);
        return AddTo(songSelect, method, body);
    }

    // Expects the text, size, and top-center position on the stack.
    private static IEnumerable<Instruction> NewNoteText(LeaderboardParts leaderboard)
    {
        (FieldDef Field, int Value) origin = TopCenter(leaderboard);
        return new[]
        {
            Instruction.Create(OpCodes.Newobj, leaderboard.NewVector),
            Instruction.Create(OpCodes.Call, VectorZero(leaderboard)),
            Instruction.Create(OpCodes.Ldc_R4, NoteDepth),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.CreateLdcI4(NoteGrey),
            Instruction.CreateLdcI4(NoteGrey),
            Instruction.CreateLdcI4(NoteGrey),
            Instruction.CreateLdcI4(Opaque),
            Instruction.Create(OpCodes.Newobj, leaderboard.NewColor),
            Instruction.Create(OpCodes.Ldc_I4_0),
            Instruction.Create(OpCodes.Newobj, leaderboard.NewText),
            Instruction.Create(OpCodes.Dup),
            Instruction.CreateLdcI4(origin.Value),
            Instruction.Create(OpCodes.Stfld, origin.Field),
        };
    }

    private static (FieldDef Field, int Value) TopCenter(
        LeaderboardParts leaderboard)
    {
        TypeDef text = leaderboard.NewText.DeclaringType.ResolveTypeDefThrow();
        List<FieldDef> fields = new List<FieldDef>();
        for (TypeDef? parent = text; parent != null;
            parent = parent.BaseType?.ResolveTypeDef())
        {
            fields.AddRange(parent.Fields);
        }
        FieldDef origin = ModuleSearch.Single(
            fields.Where(field => field.FieldType.ToTypeDefOrRef()
                ?.ResolveTypeDef()?.Fields.Any(value =>
                    value.Name == "TopCentre") == true),
            "text origin");
        TypeDef origins = origin.FieldType.ToTypeDefOrRef()
            .ResolveTypeDefThrow();
        FieldDef center = origins.Fields.Single(field =>
            field.Name == "TopCentre");
        return (origin, Convert.ToInt32(center.Constant.Value));
    }

    private static MethodDef AddTo(SongSelectParts songSelect, MethodDef method, IEnumerable<Instruction> body)
    {
        foreach (Instruction instruction in body)
        {
            method.Body.Instructions.Add(instruction);
        }
        songSelect.SongSelect.Methods.Add(method);
        return method;
    }

    // The personal best row is the only row drawn into a list of sprites.
    private static FieldDef BestSprites(SongSelectParts songSelect, RowParts row)
    {
        IList<Instruction> body = songSelect.Refresh.Body.Instructions;
        IEnumerable<FieldDef> matches = Enumerable.Range(1, body.Count - 1)
            .Where(index => body[index].Operand == row.DrawRow)
            .Where(index => body[index - 1].OpCode == OpCodes.Ldfld)
            .Select(index => (FieldDef)body[index - 1].Operand);
        return ModuleSearch.Single(matches, "personal best sprites");
    }

    private static IMethod ListAdd(ModuleDefMD module, FieldDef list)
    {
        GenericInstSig listType = (GenericInstSig)list.FieldType;
        MethodSig signature = MethodSig.CreateInstance(module.CorLibTypes.Void, new GenericVar(0));
        return new MemberRefUser(module, "Add", signature, new TypeSpecUser(listType));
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
