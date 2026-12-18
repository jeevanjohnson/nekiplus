using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// The dropdown keeps neki's own ranking setting on Global or Global (Selected Mods);
// a separate pp setting decides whether those rankings are shown sorted by pp.
public static class RankingDropdownPatch
{
    public const string GlobalPpLabel = "Global Ranking (pp)";
    public const string SelectedModsPpLabel = "Global (pp, Selected Mods)";
    public const string FillName = "NekiPlusFillRankings";
    public const string SyncName = "NekiPlusSyncPpRankings";
    public const string PpOnlyPickName = "NekiPlusPickChangesOnlyPp";

    private const string PpEntriesShownName = "NekiPlusPpEntriesShown";

    public static void Apply(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        NekiSetting setting)
    {
        FieldDef ppEntriesShown = AddPpEntriesShown(module, songSelect.SongSelect);
        MethodDef fill = MoveFillIntoMethod(module, runtime, songSelect, setting, ppEntriesShown);
        MethodDef sync = AddSync(module, runtime, songSelect, leaderboard, fill, ppEntriesShown);
        MethodDef ppOnlyPick = AddPpOnlyPick(module, runtime, songSelect, setting);

        songSelect.Refresh.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
        songSelect.Refresh.Body.Instructions.Insert(1, Instruction.Create(OpCodes.Call, sync));
        SplitPick(module, runtime, songSelect, setting, ppOnlyPick);
    }

    private static FieldDef AddPpEntriesShown(ModuleDefMD module, TypeDef songSelect)
    {
        FieldDef field = new FieldDefUser(
            PpEntriesShownName,
            new FieldSig(module.CorLibTypes.Boolean),
            FieldAttributes.Private);
        songSelect.Fields.Add(field);
        return field;
    }

    // neki fills the dropdown once; the fill moves into its own method so it can run again
    // whenever the selected map starts or stops giving pp.
    private static MethodDef MoveFillIntoMethod(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        NekiSetting setting,
        FieldDef ppEntriesShown)
    {
        IList<Instruction> setupBody = songSelect.Setup.Body.Instructions;
        Instruction shownRead = setupBody[songSelect.ShownRankingRead];
        Instruction afterTop = setupBody[songSelect.TopAdded + 1];
        Instruction afterSelectedMods = setupBody[songSelect.SelectedModsAdded + 1];
        List<Instruction> moved = TakeFill(songSelect);

        MethodDef fill = NewSongSelectMethod(FillName, MethodSig.CreateInstance(
            module.CorLibTypes.Void, module.CorLibTypes.Boolean));
        fill.ParamDefs.Add(new ParamDefUser("withPpEntries", 1));
        IList<Instruction> body = fill.Body.Instructions;
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Ldfld, songSelect.RankingDropdown));
        body.Add(Instruction.Create(OpCodes.Callvirt, songSelect.DropdownClear));
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Ldarg_1));
        body.Add(Instruction.Create(OpCodes.Stfld, ppEntriesShown));
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        foreach (Instruction instruction in moved)
        {
            body.Add(instruction);
        }
        body.Add(Instruction.Create(OpCodes.Ret));

        InsertBefore(body, afterTop, AddPpEntry(songSelect, runtime, GlobalPpLabel, OnlineRanking.Top, afterTop));
        InsertBefore(body, afterSelectedMods,
            AddPpEntry(songSelect, runtime, SelectedModsPpLabel, OnlineRanking.SelectedMods, afterSelectedMods));
        InsertAfter(body, shownRead, new[]
        {
            Instruction.Create(OpCodes.Ldsfld, setting.Field),
            Instruction.Create(OpCodes.Call, setting.Read),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, runtime.Shown),
        });

        songSelect.SongSelect.Methods.Add(fill);
        int start = songSelect.FillStart;
        setupBody.Insert(start + 1, Instruction.Create(OpCodes.Ldc_I4_1));
        setupBody.Insert(start + 2, Instruction.Create(OpCodes.Call, fill));
        return fill;
    }

    private static List<Instruction> TakeFill(SongSelectParts songSelect)
    {
        CilBody setupBody = songSelect.Setup.Body;
        int first = songSelect.FillStart + 1;
        List<Instruction> moved = setupBody.Instructions.Skip(first).Take(songSelect.FillEnd - first + 1).ToList();
        HashSet<Instruction> movedSet = moved.ToHashSet();
        EnsureSelfContained(setupBody, movedSet);
        foreach (Instruction instruction in moved)
        {
            setupBody.Instructions.Remove(instruction);
        }
        return moved;
    }

    private static void EnsureSelfContained(CilBody setupBody, HashSet<Instruction> moved)
    {
        bool usesLocals = moved.Any(instruction => instruction.Operand is Local || instruction.IsLdloc() || instruction.IsStloc());
        bool usesArguments = moved.Any(instruction => instruction.IsLdarg() && instruction.GetParameterIndex() != 0);
        bool jumpsOut = moved.Any(instruction => BranchTargets(instruction).Any(target => !moved.Contains(target)));
        bool jumpedInto = setupBody.Instructions
            .Where(instruction => !moved.Contains(instruction))
            .Any(instruction => BranchTargets(instruction).Any(moved.Contains));
        bool crossesHandler = setupBody.ExceptionHandlers.Any(handler =>
            moved.Contains(handler.TryStart) || moved.Contains(handler.TryEnd!)
            || moved.Contains(handler.HandlerStart) || moved.Contains(handler.HandlerEnd!));
        if (usesLocals || usesArguments || jumpsOut || jumpedInto || crossesHandler)
        {
            throw new PatchException("The ranking dropdown fill no longer has the expected shape.");
        }
    }

    private static IEnumerable<Instruction> BranchTargets(Instruction instruction)
    {
        return instruction.Operand switch
        {
            Instruction target => new[] { target },
            Instruction[] targets => targets,
            _ => Array.Empty<Instruction>(),
        };
    }

    private static List<Instruction> AddPpEntry(
        SongSelectParts songSelect,
        RuntimeCalls runtime,
        string label,
        int ranking,
        Instruction next)
    {
        return new List<Instruction>
        {
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Brfalse, next),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, songSelect.RankingDropdown),
            Instruction.Create(OpCodes.Ldstr, label),
            Instruction.CreateLdcI4(ranking),
            Instruction.Create(OpCodes.Call, runtime.PpTwin),
            Instruction.Create(OpCodes.Box, songSelect.RankingEnum),
            Instruction.Create(OpCodes.Callvirt, songSelect.DropdownAdd),
            Instruction.Create(OpCodes.Pop),
        };
    }

    private static MethodDef AddSync(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        MethodDef fill,
        FieldDef ppEntriesShown)
    {
        MethodDef sync = NewSongSelectMethod(SyncName, MethodSig.CreateInstance(module.CorLibTypes.Void));
        Local givesPp = new Local(module.CorLibTypes.Boolean);
        sync.Body.Variables.Add(givesPp);
        sync.Body.InitLocals = true;
        Instruction done = Instruction.Create(OpCodes.Ret);
        IList<Instruction> body = sync.Body.Instructions;
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Ldfld, songSelect.RankingDropdown));
        body.Add(Instruction.Create(OpCodes.Brfalse, done));
        body.Add(Instruction.Create(OpCodes.Call, leaderboard.CurrentMap));
        body.Add(Instruction.Create(OpCodes.Brfalse, done));
        body.Add(Instruction.Create(OpCodes.Call, leaderboard.CurrentMap));
        body.Add(Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus));
        body.Add(Instruction.Create(OpCodes.Call, runtime.GivesPp));
        body.Add(Instruction.Create(OpCodes.Stloc, givesPp));
        body.Add(Instruction.Create(OpCodes.Ldloc, givesPp));
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Ldfld, ppEntriesShown));
        body.Add(Instruction.Create(OpCodes.Beq, done));
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Ldloc, givesPp));
        body.Add(Instruction.Create(OpCodes.Call, fill));
        body.Add(done);
        songSelect.SongSelect.Methods.Add(sync);
        return sync;
    }

    // Switching between a ranking and its pp twin only re-sorts the scores neki already has.
    private static MethodDef AddPpOnlyPick(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        NekiSetting setting)
    {
        MethodDef pick = NewSongSelectMethod(PpOnlyPickName, MethodSig.CreateInstance(module.CorLibTypes.Boolean));
        Local picked = new Local(module.CorLibTypes.Int32);
        pick.Body.Variables.Add(picked);
        pick.Body.InitLocals = true;
        Instruction notOnlyPp = Instruction.Create(OpCodes.Ldc_I4_0);
        IList<Instruction> body = pick.Body.Instructions;
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Ldfld, songSelect.RankingDropdown));
        body.Add(Instruction.Create(OpCodes.Ldfld, songSelect.DropdownPick));
        body.Add(Instruction.Create(OpCodes.Unbox_Any, songSelect.RankingEnum));
        body.Add(Instruction.Create(OpCodes.Stloc, picked));
        body.Add(Instruction.Create(OpCodes.Ldloc, picked));
        body.Add(Instruction.Create(OpCodes.Call, runtime.Base));
        body.Add(Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting));
        body.Add(Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet));
        body.Add(Instruction.Create(OpCodes.Bne_Un, notOnlyPp));
        body.Add(Instruction.Create(OpCodes.Ldloc, picked));
        body.Add(Instruction.Create(OpCodes.Call, runtime.IsPp));
        body.Add(Instruction.Create(OpCodes.Ldsfld, setting.Field));
        body.Add(Instruction.Create(OpCodes.Call, setting.Read));
        body.Add(Instruction.Create(OpCodes.Beq, notOnlyPp));
        body.Add(Instruction.Create(OpCodes.Ldsfld, setting.Field));
        body.Add(Instruction.Create(OpCodes.Ldloc, picked));
        body.Add(Instruction.Create(OpCodes.Call, runtime.IsPp));
        body.Add(Instruction.Create(OpCodes.Callvirt, setting.Write));
        body.Add(Instruction.Create(OpCodes.Ldarg_0));
        body.Add(Instruction.Create(OpCodes.Ldc_I4_1));
        body.Add(Instruction.Create(OpCodes.Call, songSelect.Refresh));
        body.Add(Instruction.Create(OpCodes.Ldc_I4_1));
        body.Add(Instruction.Create(OpCodes.Ret));
        body.Add(notOnlyPp);
        body.Add(Instruction.Create(OpCodes.Ret));
        songSelect.SongSelect.Methods.Add(pick);
        return pick;
    }

    // neki stores the picked value as its ranking; a pp twin is stored as its plain ranking plus the pp setting.
    private static void SplitPick(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        NekiSetting setting,
        MethodDef ppOnlyPick)
    {
        CilBody handler = songSelect.OnRankingPicked.Body;
        Local isPp = new Local(module.CorLibTypes.Boolean);
        handler.Variables.Add(isPp);
        Instruction unbox = handler.Instructions.First(instruction => instruction.OpCode == OpCodes.Unbox_Any);
        InsertAfter(handler.Instructions, unbox, new[]
        {
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Call, runtime.IsPp),
            Instruction.Create(OpCodes.Stloc, isPp),
            Instruction.Create(OpCodes.Ldsfld, setting.Field),
            Instruction.Create(OpCodes.Ldloc, isPp),
            Instruction.Create(OpCodes.Callvirt, setting.Write),
            Instruction.Create(OpCodes.Call, runtime.Base),
        });

        Instruction originalStart = handler.Instructions[0];
        InsertBefore(handler.Instructions, originalStart, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, ppOnlyPick),
            Instruction.Create(OpCodes.Brfalse, originalStart),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static MethodDef NewSongSelectMethod(string name, MethodSig signature)
    {
        MethodAttributes attributes = MethodAttributes.Private | MethodAttributes.HideBySig;
        return new MethodDefUser(name, signature, attributes) { Body = new CilBody() };
    }

    public static void InsertBefore(IList<Instruction> body, Instruction anchor, IList<Instruction> added)
    {
        int index = body.IndexOf(anchor);
        for (int offset = 0; offset < added.Count; offset++)
        {
            body.Insert(index + offset, added[offset]);
        }
    }

    public static void InsertAfter(IList<Instruction> body, Instruction anchor, IList<Instruction> added)
    {
        InsertBefore(body, body[body.IndexOf(anchor) + 1], added);
    }

    // Branches that landed on target now land on the first added instruction.
    public static void ReplaceKeepingBranches(IList<Instruction> body, Instruction target, IList<Instruction> added)
    {
        int index = body.IndexOf(target);
        target.OpCode = added[0].OpCode;
        target.Operand = added[0].Operand;
        for (int offset = 1; offset < added.Count; offset++)
        {
            body.Insert(index + offset, added[offset]);
        }
    }

    public static void InsertBeforeTarget(IList<Instruction> body, Instruction target, IList<Instruction> added)
    {
        Instruction original = new Instruction(target.OpCode, target.Operand);
        ReplaceKeepingBranches(body, target, added.Append(original).ToList());
    }
}
