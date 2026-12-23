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
        Weaver weaver,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        OnlineFetchParts fetch,
        NekiSetting setting,
        NekiSetting friends)
    {
        MenuParts menus = MenuParts.Add(weaver.Module, songSelect);
        MethodDef fillScopes = AddFillScopes(weaver, runtime, songSelect, menus, setting, friends);
        MethodDef fillSorts = AddFillSorts(weaver, runtime, songSelect, menus, setting, friends);
        MethodDef sync = AddSync(
            weaver, runtime, songSelect, leaderboard, fetch, menus, friends, fillScopes, fillSorts);
        MethodDef sortPicked = AddSortPicked(weaver, songSelect);
        MethodDef ppOnlyPick = AddPpOnlyPick(weaver, runtime, songSelect, setting, friends);

        ReplaceNekiFill(weaver.Into(songSelect.Setup), songSelect, fillScopes, fillSorts);
        CreateSortMenu(weaver.Into(songSelect.Setup), songSelect, menus, sortPicked);
        weaver.Into(songSelect.Refresh).AtStart(new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, sync),
        });
        SplitPick(weaver, runtime, songSelect, setting, friends, ppOnlyPick);
        CombineReads(weaver, runtime, songSelect, menus, ppOnlyPick);
    }

    // neki's one fill of its menu is removed; the setup fills both menus instead.
    private static void ReplaceNekiFill(
        WovenMethod setup,
        SongSelectParts songSelect,
        MethodDef fillScopes,
        MethodDef fillSorts)
    {
        setup.Remove(songSelect.Fill);
        setup.After(songSelect.FillStart, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Call, fillScopes),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Call, fillSorts),
        });
    }

    // The sort menu is a copy of neki's menu, made right after it; both share neki's place, side by side.
    private static void CreateSortMenu(
        WovenMethod setup, SongSelectParts songSelect, MenuParts menus, MethodDef sortPicked)
    {
        IList<Instruction> setupBody = songSelect.Setup.Body.Instructions;
        List<Instruction> nekiMenu = MenuParts.NekiMenuCreation(setupBody, songSelect.RankingDropdown);
        List<Instruction> copy = nekiMenu.Select(instruction => CopyForSortMenu(instruction, songSelect, menus)).ToList();
        foreach (Instruction instruction in nekiMenu.Where(IsNekiWidth))
        {
            setup.Rewrite(instruction, OpCodes.Ldc_R4, MenuWidth);
        }
        setup.After(nekiMenu[nekiMenu.Count - 1], Jumps.SkipNewCode, copy);

        Instruction registered = menus.PickHandlerRegistered(setupBody, songSelect.OnRankingPicked);
        setup.After(registered, Jumps.SkipNewCode, new[]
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
        Weaver weaver,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        MenuParts menus,
        NekiSetting setting,
        NekiSetting friends)
    {
        MethodDef fill = NewSongSelectMethod(ScopesFillName, MethodSig.CreateInstance(
            weaver.Module.CorLibTypes.Void, weaver.Module.CorLibTypes.Boolean));
        fill.ParamDefs.Add(new ParamDefUser("withFriends", 1));
        Local scope = AddLocal(weaver.Module, fill);
        List<Instruction> body = new List<Instruction>();
        Instruction online = Instruction.Create(OpCodes.Nop);
        Instruction select = Instruction.Create(OpCodes.Nop);
        body.AddRange(new[]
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
        body.AddRange(AddItem(songSelect, songSelect.RankingDropdown, Scopes[0].Label, Scopes[0].Value));
        body.AddRange(new[]
        {
            Instruction.Create(OpCodes.Call, menus.FullyOffline),
            Instruction.Create(OpCodes.Brtrue, select),
        });
        body.AddRange(AddItem(songSelect, songSelect.RankingDropdown, Scopes[1].Label, Scopes[1].Value));
        body.AddRange(AddItemIf(songSelect, songSelect.RankingDropdown, Scopes[2].Label, Scopes[2].Value, new[]
        {
            Instruction.Create(OpCodes.Ldarg_1),
        }));
        body.Add(select);
        body.AddRange(ShownPick(songSelect, setting, FriendsVisible(runtime, friends, Instruction.Create(OpCodes.Ldarg_1)),
            runtime, Instruction.Create(OpCodes.Ldc_I4_1)));
        body.Add(Instruction.Create(OpCodes.Call, runtime.MenuScope));
        body.Add(Instruction.Create(OpCodes.Stloc, scope));
        body.AddRange(SelectItem(songSelect, songSelect.RankingDropdown, scope));
        body.Add(Instruction.Create(OpCodes.Ret));
        return weaver.Add(songSelect.SongSelect, fill, body);
    }

    private static MethodDef AddFillSorts(
        Weaver weaver,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        MenuParts menus,
        NekiSetting setting,
        NekiSetting friends)
    {
        MethodDef fill = NewSongSelectMethod(SortsFillName, MethodSig.CreateInstance(
            weaver.Module.CorLibTypes.Void, weaver.Module.CorLibTypes.Boolean));
        fill.ParamDefs.Add(new ParamDefUser("withPpEntries", 1));
        Local shown = AddLocal(weaver.Module, fill);
        Local scope = AddLocal(weaver.Module, fill);
        Local sort = AddLocal(weaver.Module, fill);
        List<Instruction> body = new List<Instruction>();
        body.AddRange(new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.SortMenu),
            Instruction.Create(OpCodes.Callvirt, songSelect.DropdownClear),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Stfld, menus.PpEntriesShown),
        });
        body.AddRange(ShownPick(songSelect, setting, FriendsShown(runtime, menus, friends),
            runtime, Instruction.Create(OpCodes.Ldarg_1)));
        body.AddRange(new[]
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
        body.AddRange(AddItem(songSelect, menus.SortMenu, "Score", 0));
        body.AddRange(AddItemIf(songSelect, menus.SortMenu, "pp", 1, new[]
        {
            Instruction.Create(OpCodes.Ldloc, scope),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, runtime.MenuOffersPp),
        }));
        body.AddRange(AddItemIf(songSelect, menus.SortMenu, "Mods", 2, new[]
        {
            Instruction.Create(OpCodes.Ldloc, scope),
            Instruction.Create(OpCodes.Call, runtime.MenuOffersMods),
        }));
        body.AddRange(AddItemIf(songSelect, menus.SortMenu, "pp + Mods", 3, new[]
        {
            Instruction.Create(OpCodes.Ldloc, scope),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Call, runtime.MenuOffersPpMods),
        }));
        body.AddRange(SelectItem(songSelect, menus.SortMenu, sort));
        body.Add(Instruction.Create(OpCodes.Ret));
        return weaver.Add(songSelect.SongSelect, fill, body);
    }

    private static Local AddLocal(ModuleDefMD module, MethodDef method)
    {
        Local local = new Local(module.CorLibTypes.Int32);
        method.Body.Variables.Add(local);
        method.Body.InitLocals = true;
        return local;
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
        Weaver weaver,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        OnlineFetchParts fetch,
        MenuParts menus,
        NekiSetting friends,
        MethodDef fillScopes,
        MethodDef fillSorts)
    {
        MethodDef sync = NewSongSelectMethod(SyncName, MethodSig.CreateInstance(weaver.Module.CorLibTypes.Void));
        Local givesPp = new Local(weaver.Module.CorLibTypes.Boolean);
        Local hasBoard = new Local(weaver.Module.CorLibTypes.Boolean);
        sync.Body.Variables.Add(givesPp);
        sync.Body.Variables.Add(hasBoard);
        sync.Body.InitLocals = true;
        Instruction done = Instruction.Create(OpCodes.Ret);
        Instruction sameScopes = Instruction.Create(OpCodes.Ldloc, givesPp);
        Instruction refillSorts = Instruction.Create(OpCodes.Ldarg_0);
        List<Instruction> body = new List<Instruction>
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
        };
        body.AddRange(FriendsShown(runtime, menus, friends));
        body.AddRange(new[]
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
        return weaver.Add(songSelect.SongSelect, sync, body);
    }

    private static MethodDef AddSortPicked(Weaver weaver, SongSelectParts songSelect)
    {
        MethodDef picked = NewSongSelectMethod(SortPickedName, songSelect.OnRankingPicked.MethodSig.Clone());
        picked.ParamDefs.Add(new ParamDefUser("sender", 1));
        picked.ParamDefs.Add(new ParamDefUser("change", 2));
        return weaver.Add(songSelect.SongSelect, picked, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldarg_2),
            Instruction.Create(OpCodes.Call, songSelect.OnRankingPicked),
            Instruction.Create(OpCodes.Ret),
        });
    }

    // Wherever neki reads its menu's pick, the two menus' picks are combined into one.
    private static void CombineReads(
        Weaver weaver, RuntimeCalls runtime, SongSelectParts songSelect, MenuParts menus, MethodDef ppOnlyPick)
    {
        foreach (MethodDef method in new[] { songSelect.OnRankingPicked, ppOnlyPick })
        {
            WovenMethod code = weaver.Into(method);
            Instruction unbox = code.Code.Only(instruction => instruction.OpCode == OpCodes.Unbox_Any);
            code.After(unbox, Jumps.SkipNewCode, new[]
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
        Weaver weaver,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        NekiSetting setting,
        NekiSetting friends)
    {
        MethodDef pick = NewSongSelectMethod(PpOnlyPickName, MethodSig.CreateInstance(weaver.Module.CorLibTypes.Boolean));
        Local picked = new Local(weaver.Module.CorLibTypes.Int32);
        pick.Body.Variables.Add(picked);
        pick.Body.InitLocals = true;
        Instruction notOnlyPp = Instruction.Create(OpCodes.Ldc_I4_0);
        List<Instruction> body = new List<Instruction>();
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
        return weaver.Add(songSelect.SongSelect, pick, body);
    }

    // neki stores the picked value as its ranking; a twin is stored as its plain ranking plus the pp and friend settings.
    private static void SplitPick(
        Weaver weaver,
        RuntimeCalls runtime,
        SongSelectParts songSelect,
        NekiSetting setting,
        NekiSetting friends,
        MethodDef ppOnlyPick)
    {
        WovenMethod handler = weaver.Into(songSelect.OnRankingPicked);
        Local isPp = handler.AddLocal(weaver.Module.CorLibTypes.Boolean);
        Local isFriend = handler.AddLocal(weaver.Module.CorLibTypes.Boolean);
        Instruction unbox = handler.Code.Only(instruction => instruction.OpCode == OpCodes.Unbox_Any);
        handler.After(unbox, Jumps.SkipNewCode, new[]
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

        Instruction originalStart = handler.First;
        handler.AtStart(new[]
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
}
