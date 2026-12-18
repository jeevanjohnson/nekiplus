using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Two menus side by side: whose scores (Local, Global, Friends) and how they are picked (Score, pp, Mods, pp + Mods).
// neki's own ranking setting stays on Local, Local (pp), Global or Global (Selected Mods);
// separate pp and friend settings say whether an online ranking is sorted by pp or shows friends.
public static class RankingDropdownPatch
{
    public const string ScopesFillName = "NekiPlusFillScopes";
    public const string SortsFillName = "NekiPlusFillSorts";
    public const string SyncName = "NekiPlusSyncRankingMenus";
    public const string SortPickedName = "NekiPlusSortPicked";
    public const string PpOnlyPickName = "NekiPlusPickChangesOnlyPp";

    private const float MenuTop = 73.5f;
    private const float ScopeLeft = 5f;
    private const float SortLeft = 101f;
    private const float NekiMenuWidth = 190f;
    private const float MenuWidth = 94f;
    private const float NekiMenuLeft = 5f;

    private static readonly (string Label, int Value)[] Scopes =
    {
        ("Local", 0),
        ("Global", 1),
        ("Friends", 201),
    };

    public static void Apply(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        OnlineFetchParts fetch,
        NekiSetting setting,
        NekiSetting friends)
    {
        MenuParts menus = MenuParts.Add(module, songSelect);
        MethodDef fillScopes = AddFillScopes(module, runtime, songSelect, menus, setting, friends);
        MethodDef fillSorts = AddFillSorts(module, runtime, songSelect, menus, setting, friends);
        MethodDef sync = AddSync(module, runtime, songSelect, leaderboard, fetch, menus, friends, fillScopes, fillSorts);
        MethodDef sortPicked = AddSortPicked(module, songSelect);
        MethodDef ppOnlyPick = AddPpOnlyPick(module, runtime, songSelect, setting, friends);

        ReplaceNekiFill(module, songSelect, fillScopes, fillSorts);
        CreateSortMenu(songSelect, menus, sortPicked);
        songSelect.Refresh.Body.Instructions.Insert(0, Instruction.Create(OpCodes.Ldarg_0));
        songSelect.Refresh.Body.Instructions.Insert(1, Instruction.Create(OpCodes.Call, sync));
        SplitPick(module, runtime, songSelect, setting, friends, ppOnlyPick);
        CombineReads(runtime, songSelect, menus, ppOnlyPick);
    }

    // neki's one fill of its menu is removed; the setup fills both menus instead.
    private static void ReplaceNekiFill(
        ModuleDefMD module,
        SongSelectParts songSelect,
        MethodDef fillScopes,
        MethodDef fillSorts)
    {
        TakeFill(songSelect);
        IList<Instruction> setupBody = songSelect.Setup.Body.Instructions;
        int start = songSelect.FillStart;
        setupBody.Insert(start + 1, Instruction.Create(OpCodes.Ldc_I4_1));
        setupBody.Insert(start + 2, Instruction.Create(OpCodes.Call, fillScopes));
        setupBody.Insert(start + 3, Instruction.Create(OpCodes.Ldarg_0));
        setupBody.Insert(start + 4, Instruction.Create(OpCodes.Ldc_I4_1));
        setupBody.Insert(start + 5, Instruction.Create(OpCodes.Call, fillSorts));
    }

    private static void TakeFill(SongSelectParts songSelect)
    {
        CilBody setupBody = songSelect.Setup.Body;
        int first = songSelect.FillStart + 1;
        List<Instruction> moved = setupBody.Instructions.Skip(first).Take(songSelect.FillEnd - first + 1).ToList();
        EnsureSelfContained(setupBody, moved.ToHashSet());
        foreach (Instruction instruction in moved)
        {
            setupBody.Instructions.Remove(instruction);
        }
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

    // The sort menu is a copy of neki's menu, made right after it; both share neki's place, side by side.
    private static void CreateSortMenu(SongSelectParts songSelect, MenuParts menus, MethodDef sortPicked)
    {
        IList<Instruction> setupBody = songSelect.Setup.Body.Instructions;
        List<Instruction> nekiMenu = MenuParts.NekiMenuCreation(setupBody, songSelect.RankingDropdown);
        List<Instruction> copy = nekiMenu.Select(instruction => CopyForSortMenu(instruction, songSelect, menus)).ToList();
        foreach (Instruction instruction in nekiMenu.Where(IsNekiWidth))
        {
            instruction.Operand = MenuWidth;
        }
        InsertAfter(setupBody, nekiMenu[nekiMenu.Count - 1], copy);

        Instruction registered = menus.PickHandlerRegistered(setupBody, songSelect.OnRankingPicked);
        InsertAfter(setupBody, registered, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.SortMenu),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldftn, sortPicked),
            Instruction.Create(OpCodes.Newobj, menus.NewEventHandler(setupBody, registered)),
            Instruction.Create(OpCodes.Callvirt, (IMethod)registered.Operand),
        });
    }

    private static bool IsNekiWidth(Instruction instruction)
    {
        return instruction.OpCode == OpCodes.Ldc_R4 && (float)instruction.Operand == NekiMenuWidth;
    }

    private static Instruction CopyForSortMenu(Instruction instruction, SongSelectParts songSelect, MenuParts menus)
    {
        if (instruction.Operand is IField field && field.FullName == songSelect.RankingDropdown.FullName)
        {
            return new Instruction(instruction.OpCode, menus.SortMenu);
        }
        if (IsNekiWidth(instruction))
        {
            return Instruction.Create(OpCodes.Ldc_R4, MenuWidth);
        }
        bool isLeft = instruction.OpCode == OpCodes.Ldc_R4 && (float)instruction.Operand == NekiMenuLeft;
        return isLeft ? Instruction.Create(OpCodes.Ldc_R4, SortLeft) : new Instruction(instruction.OpCode, instruction.Operand);
    }

    private static MethodDef AddFillScopes(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        MenuParts menus,
        NekiSetting setting,
        NekiSetting friends)
    {
        MethodDef fill = NewSongSelectMethod(ScopesFillName, MethodSig.CreateInstance(
            module.CorLibTypes.Void, module.CorLibTypes.Boolean));
        fill.ParamDefs.Add(new ParamDefUser("withFriends", 1));
        Local scope = AddLocal(module, fill);
        IList<Instruction> body = fill.Body.Instructions;
        Instruction online = Instruction.Create(OpCodes.Nop);
        Instruction select = Instruction.Create(OpCodes.Nop);
        AddAll(body, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, songSelect.RankingDropdown),
            Instruction.Create(OpCodes.Callvirt, songSelect.DropdownClear),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Stfld, menus.FriendsShown),
            Instruction.Create(OpCodes.Call, menus.FullyOffline),
            Instruction.Create(OpCodes.Brfalse, online),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Call, runtime.MenuOffline),
            Instruction.Create(OpCodes.Callvirt, menus.RankingSettingSet),
            online,
        });
        AddAll(body, AddItem(songSelect, songSelect.RankingDropdown, Scopes[0].Label, Scopes[0].Value));
        AddAll(body, new[]
        {
            Instruction.Create(OpCodes.Call, menus.FullyOffline),
            Instruction.Create(OpCodes.Brtrue, select),
        });
        AddAll(body, AddItem(songSelect, songSelect.RankingDropdown, Scopes[1].Label, Scopes[1].Value));
        AddAll(body, AddItemIf(songSelect, songSelect.RankingDropdown, Scopes[2].Label, Scopes[2].Value, new[]
        {
            Instruction.Create(OpCodes.Ldarg_1),
        }));
        body.Add(select);
        AddAll(body, ShownPick(songSelect, setting, FriendsVisible(runtime, friends, Instruction.Create(OpCodes.Ldarg_1)),
            runtime, Instruction.Create(OpCodes.Ldc_I4_1)));
        body.Add(Instruction.Create(OpCodes.Call, runtime.MenuScope));
        body.Add(Instruction.Create(OpCodes.Stloc, scope));
        AddAll(body, SelectItem(songSelect, songSelect.RankingDropdown, scope));
        body.Add(Instruction.Create(OpCodes.Ret));
        songSelect.SongSelect.Methods.Add(fill);
        return fill;
    }

    private static MethodDef AddFillSorts(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        MenuParts menus,
        NekiSetting setting,
        NekiSetting friends)
    {
        MethodDef fill = NewSongSelectMethod(SortsFillName, MethodSig.CreateInstance(
            module.CorLibTypes.Void, module.CorLibTypes.Boolean));
        fill.ParamDefs.Add(new ParamDefUser("withPpEntries", 1));
        Local shown = AddLocal(module, fill);
        Local scope = AddLocal(module, fill);
        Local sort = AddLocal(module, fill);
        IList<Instruction> body = fill.Body.Instructions;
        AddAll(body, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.SortMenu),
            Instruction.Create(OpCodes.Callvirt, songSelect.DropdownClear),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Stfld, menus.PpEntriesShown),
        });
        AddAll(body, ShownPick(songSelect, setting, FriendsShown(runtime, menus, friends),
            runtime, Instruction.Create(OpCodes.Ldarg_1)));
        AddAll(body, new[]
        {
            Instruction.Create(OpCodes.Stloc, shown),
            Instruction.Create(OpCodes.Ldloc, shown),
            Instruction.Create(OpCodes.Call, runtime.MenuScope),
            Instruction.Create(OpCodes.Stloc, scope),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldloc, scope),
            Instruction.Create(OpCodes.Stfld, menus.FilledScope),
            Instruction.Create(OpCodes.Ldloc, shown),
            Instruction.Create(OpCodes.Call, runtime.MenuSort),
            Instruction.Create(OpCodes.Stloc, sort),
        });
        AddAll(body, AddItem(songSelect, menus.SortMenu, "Score", 0));
        AddAll(body, AddItemIf(songSelect, menus.SortMenu, "pp", 1, new[]
        {
            Instruction.Create(OpCodes.Ldloc, scope),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, runtime.MenuOffersPp),
        }));
        AddAll(body, AddItemIf(songSelect, menus.SortMenu, "Mods", 2, new[]
        {
            Instruction.Create(OpCodes.Ldloc, scope),
            Instruction.Create(OpCodes.Call, runtime.MenuOffersMods),
        }));
        AddAll(body, AddItemIf(songSelect, menus.SortMenu, "pp + Mods", 3, new[]
        {
            Instruction.Create(OpCodes.Ldloc, scope),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, runtime.MenuOffersPpMods),
        }));
        AddAll(body, SelectItem(songSelect, menus.SortMenu, sort));
        body.Add(Instruction.Create(OpCodes.Ret));
        songSelect.SongSelect.Methods.Add(fill);
        return fill;
    }

    private static Local AddLocal(ModuleDefMD module, MethodDef method)
    {
        Local local = new Local(module.CorLibTypes.Int32);
        method.Body.Variables.Add(local);
        method.Body.InitLocals = true;
        return local;
    }

    private static void AddAll(IList<Instruction> body, IEnumerable<Instruction> added)
    {
        foreach (Instruction instruction in added)
        {
            body.Add(instruction);
        }
    }

    // The pick neki's setting and the pp and friend settings stand for, as the menus show it.
    private static IEnumerable<Instruction> ShownPick(
        SongSelectParts songSelect,
        NekiSetting setting,
        IEnumerable<Instruction> friendsVisible,
        RuntimeCalls runtime,
        Instruction ppEntriesShown)
    {
        return new[]
        {
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Ldsfld, setting.Field),
            Instruction.Create(OpCodes.Call, setting.Read),
        }
            .Concat(friendsVisible)
            .Append(ppEntriesShown)
            .Append(Instruction.Create(OpCodes.Call, runtime.Shown));
    }

    // A Friends pick stays saved on maps with no leaderboard, but the menus show Global there.
    private static IEnumerable<Instruction> FriendsVisible(
        RuntimeCalls runtime,
        NekiSetting friends,
        params Instruction[] offered)
    {
        return new[]
        {
            Instruction.Create(OpCodes.Ldsfld, friends.Field),
            Instruction.Create(OpCodes.Call, friends.Read),
        }
            .Concat(offered)
            .Append(Instruction.Create(OpCodes.Call, runtime.MenuVisible));
    }

    private static IEnumerable<Instruction> FriendsShown(RuntimeCalls runtime, MenuParts menus, NekiSetting friends)
    {
        return FriendsVisible(
            runtime,
            friends,
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.FriendsShown));
    }

    private static IEnumerable<Instruction> AddItem(SongSelectParts songSelect, IField menu, string label, int value)
    {
        return new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menu),
            Instruction.Create(OpCodes.Ldstr, label),
            Instruction.CreateLdcI4(value),
            Instruction.Create(OpCodes.Box, songSelect.RankingEnum),
            Instruction.Create(OpCodes.Callvirt, songSelect.DropdownAdd),
            Instruction.Create(OpCodes.Pop),
        };
    }

    private static IEnumerable<Instruction> AddItemIf(
        SongSelectParts songSelect,
        IField menu,
        string label,
        int value,
        IEnumerable<Instruction> offered)
    {
        Instruction next = Instruction.Create(OpCodes.Nop);
        return offered
            .Append(Instruction.Create(OpCodes.Brfalse, next))
            .Concat(AddItem(songSelect, menu, label, value))
            .Append(next);
    }

    private static IEnumerable<Instruction> SelectItem(SongSelectParts songSelect, IField menu, Local value)
    {
        return new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menu),
            Instruction.Create(OpCodes.Ldloc, value),
            Instruction.Create(OpCodes.Box, songSelect.RankingEnum),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Callvirt, songSelect.DropdownSelect),
            Instruction.Create(OpCodes.Pop),
        };
    }

    // Friends shows only on maps with a leaderboard; the sort menu follows pp and the scope.
    private static MethodDef AddSync(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        OnlineFetchParts fetch,
        MenuParts menus,
        NekiSetting friends,
        MethodDef fillScopes,
        MethodDef fillSorts)
    {
        MethodDef sync = NewSongSelectMethod(SyncName, MethodSig.CreateInstance(module.CorLibTypes.Void));
        Local givesPp = new Local(module.CorLibTypes.Boolean);
        Local hasBoard = new Local(module.CorLibTypes.Boolean);
        sync.Body.Variables.Add(givesPp);
        sync.Body.Variables.Add(hasBoard);
        sync.Body.InitLocals = true;
        Instruction done = Instruction.Create(OpCodes.Ret);
        Instruction sameScopes = Instruction.Create(OpCodes.Ldloc, givesPp);
        Instruction refillSorts = Instruction.Create(OpCodes.Ldarg_0);
        AddAll(sync.Body.Instructions, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.SortMenu),
            Instruction.Create(OpCodes.Brfalse, done),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Brfalse, done),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
            Instruction.Create(OpCodes.Call, runtime.GivesPp),
            Instruction.Create(OpCodes.Stloc, givesPp),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, fetch.BeatmapIdOfMap),
            Instruction.Create(OpCodes.Call, runtime.HasLeaderboard),
            Instruction.Create(OpCodes.Stloc, hasBoard),
            Instruction.Create(OpCodes.Ldloc, hasBoard),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.FriendsShown),
            Instruction.Create(OpCodes.Beq, sameScopes),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldloc, hasBoard),
            Instruction.Create(OpCodes.Call, fillScopes),
            Instruction.Create(OpCodes.Br, refillSorts),
            sameScopes,
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.PpEntriesShown),
            Instruction.Create(OpCodes.Bne_Un, refillSorts),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
        });
        AddAll(sync.Body.Instructions, FriendsShown(runtime, menus, friends));
        AddAll(sync.Body.Instructions, new[]
        {
            Instruction.Create(OpCodes.Call, runtime.MenuScopeOf),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.FilledScope),
            Instruction.Create(OpCodes.Beq, done),
            refillSorts,
            Instruction.Create(OpCodes.Ldloc, givesPp),
            Instruction.Create(OpCodes.Call, fillSorts),
            done,
        });
        songSelect.SongSelect.Methods.Add(sync);
        return sync;
    }

    private static MethodDef AddSortPicked(ModuleDefMD module, SongSelectParts songSelect)
    {
        MethodDef picked = NewSongSelectMethod(SortPickedName, songSelect.OnRankingPicked.MethodSig.Clone());
        picked.ParamDefs.Add(new ParamDefUser("sender", 1));
        picked.ParamDefs.Add(new ParamDefUser("change", 2));
        AddAll(picked.Body.Instructions, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldarg_2),
            Instruction.Create(OpCodes.Call, songSelect.OnRankingPicked),
            Instruction.Create(OpCodes.Ret),
        });
        songSelect.SongSelect.Methods.Add(picked);
        return picked;
    }

    // Wherever neki reads its menu's pick, the two menus' picks are combined into one.
    private static void CombineReads(RuntimeCalls runtime, SongSelectParts songSelect, MenuParts menus, MethodDef ppOnlyPick)
    {
        foreach (MethodDef method in new[] { songSelect.OnRankingPicked, ppOnlyPick })
        {
            IList<Instruction> body = method.Body.Instructions;
            Instruction unbox = body.First(instruction => instruction.OpCode == OpCodes.Unbox_Any);
            InsertAfter(body, unbox, new[]
            {
                Instruction.Create(OpCodes.Ldarg_0),
                Instruction.Create(OpCodes.Ldfld, menus.SortMenu),
                Instruction.Create(OpCodes.Ldfld, songSelect.DropdownPick),
                Instruction.Create(OpCodes.Unbox_Any, songSelect.RankingEnum),
                Instruction.Create(OpCodes.Call, runtime.MenuCombine),
            });
        }
    }

    // Switching between a Global ranking and its pp twin only re-sorts the scores neki already has.
    private static MethodDef AddPpOnlyPick(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        NekiSetting setting,
        NekiSetting friends)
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
        body.Add(Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting));
        body.Add(Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet));
        body.Add(Instruction.Create(OpCodes.Ldsfld, setting.Field));
        body.Add(Instruction.Create(OpCodes.Call, setting.Read));
        body.Add(Instruction.Create(OpCodes.Ldsfld, friends.Field));
        body.Add(Instruction.Create(OpCodes.Call, friends.Read));
        body.Add(Instruction.Create(OpCodes.Call, runtime.OnlyResorts));
        body.Add(Instruction.Create(OpCodes.Brfalse, notOnlyPp));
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

    // neki stores the picked value as its ranking; a twin is stored as its plain ranking plus the pp and friend settings.
    private static void SplitPick(
        ModuleDefMD module,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        NekiSetting setting,
        NekiSetting friends,
        MethodDef ppOnlyPick)
    {
        CilBody handler = songSelect.OnRankingPicked.Body;
        Local isPp = new Local(module.CorLibTypes.Boolean);
        Local isFriend = new Local(module.CorLibTypes.Boolean);
        handler.Variables.Add(isPp);
        handler.Variables.Add(isFriend);
        Instruction unbox = handler.Instructions.First(instruction => instruction.OpCode == OpCodes.Unbox_Any);
        InsertAfter(handler.Instructions, unbox, new[]
        {
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Call, runtime.IsPp),
            Instruction.Create(OpCodes.Stloc, isPp),
            Instruction.Create(OpCodes.Ldsfld, setting.Field),
            Instruction.Create(OpCodes.Ldloc, isPp),
            Instruction.Create(OpCodes.Callvirt, setting.Write),
            Instruction.Create(OpCodes.Dup),
            Instruction.Create(OpCodes.Call, runtime.IsFriend),
            Instruction.Create(OpCodes.Stloc, isFriend),
            Instruction.Create(OpCodes.Ldsfld, friends.Field),
            Instruction.Create(OpCodes.Ldloc, isFriend),
            Instruction.Create(OpCodes.Callvirt, friends.Write),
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

