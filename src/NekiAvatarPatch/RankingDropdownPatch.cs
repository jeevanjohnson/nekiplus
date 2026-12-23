using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace NekiAvatarPatch;

// Two menus side by side: whose scores (Local, Global, Friends) and how they are picked (Score, pp, Mods, pp + Mods).
// neki's own ranking setting stays on Local, Local (pp), Global or Global (Selected Mods);
// separate pp and friend settings say whether an online ranking is sorted by pp or shows friends.
public static class RankingDropdownPatch
{
    public const string SavedName = "NekiPlusSavedRanking";
    public const string StartName = "NekiPlusStartRankingMenus";
    public const string SyncName = "NekiPlusSyncRankingMenus";
    public const string ShowName = "NekiPlusShowRankingMenus";
    public const string FillName = "NekiPlusFillRankingMenu";
    public const string SortPickedName = "NekiPlusSortPicked";

    private const float NekiMenuWidth = 190f;
    private const float NekiTextSize = 14f;
    private const float TextSize = 13f;
    private const float ScopeWidth = 56f;
    private const float SortLeft = 64f;
    private const float SortWidth = 72f;
    private const float NekiMenuLeft = 5f;

    public static void Apply(
        Weaver weaver,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        OnlineFetchParts fetch,
        NekiSetting byPp,
        NekiSetting friends)
    {
        MenuCalls runtime = new MenuCalls(weaver);
        MenuParts menus = MenuParts.Add(songSelect, runtime.Menus);
        MethodDef saved = AddSaved(weaver, runtime, songSelect, byPp, friends);
        MethodDef fill = AddFill(weaver, runtime, songSelect);
        MethodDef show = AddShow(weaver, runtime, songSelect, menus, fill);
        MethodDef start = AddStart(weaver, runtime, songSelect, menus, saved, show);
        MethodDef sync = AddSync(weaver, runtime, songSelect, leaderboard, fetch, menus, saved, show);

        ReplaceNekiFill(weaver.Into(songSelect.Setup), songSelect, start);
        CreateSortMenu(weaver.Into(songSelect.Setup), songSelect, menus, AddSortPicked(weaver, songSelect));
        weaver.Into(songSelect.Refresh).AtStart(new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, sync),
        });
        SavePick(weaver, runtime, songSelect, menus, byPp, friends, saved);
    }

    // neki's one fill of its menu is removed; the setup fills both menus instead.
    private static void ReplaceNekiFill(WovenMethod setup, SongSelectParts songSelect, MethodDef start)
    {
        setup.Remove(songSelect.Fill);
        setup.After(songSelect.FillStart, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Call, start),
        });
    }

    // The sort menu is a copy of neki's menu, made right after it; both share neki's place with the friends button.
    private static void CreateSortMenu(
        WovenMethod setup, SongSelectParts songSelect, MenuParts menus, MethodDef sortPicked)
    {
        IList<Instruction> setupBody = songSelect.Setup.Body.Instructions;
        List<Instruction> nekiMenu = MenuParts.NekiMenuCreation(setupBody, songSelect.RankingDropdown);
        List<Instruction> copy = nekiMenu.Select(instruction => CopyForSortMenu(instruction, songSelect, menus)).ToList();
        foreach (Instruction instruction in nekiMenu.Where(IsNekiWidth))
        {
            setup.Rewrite(instruction, OpCodes.Ldc_R4, ScopeWidth);
        }
        foreach (Instruction instruction in nekiMenu.Where(IsNekiTextSize))
        {
            setup.Rewrite(instruction, OpCodes.Ldc_R4, TextSize);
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

    private static bool IsNekiTextSize(Instruction instruction)
    {
        return instruction.OpCode == OpCodes.Ldc_R4 && (float)instruction.Operand == NekiTextSize;
    }

    private static Instruction CopyForSortMenu(Instruction instruction, SongSelectParts songSelect, MenuParts menus)
    {
        if (instruction.Operand is IField field && field.FullName == songSelect.RankingDropdown.FullName)
        {
            return new Instruction(instruction.OpCode, menus.SortMenu);
        }
        if (IsNekiWidth(instruction))
        {
            return Instruction.Create(OpCodes.Ldc_R4, SortWidth);
        }
        if (IsNekiTextSize(instruction))
        {
            return Instruction.Create(OpCodes.Ldc_R4, TextSize);
        }
        bool isLeft = instruction.OpCode == OpCodes.Ldc_R4 && (float)instruction.Operand == NekiMenuLeft;
        return isLeft ? Instruction.Create(OpCodes.Ldc_R4, SortLeft) : new Instruction(instruction.OpCode, instruction.Operand);
    }

    private static MethodDef AddSaved(
        Weaver weaver, MenuCalls runtime, SongSelectParts songSelect, NekiSetting byPp, NekiSetting friends)
    {
        MethodDef saved = new MethodDefUser(
            SavedName,
            MethodSig.CreateStatic(runtime.Saved),
            MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig);
        return weaver.Add(songSelect.SongSelect, saved, new[]
        {
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Callvirt, songSelect.RankingSettingGet),
            Instruction.Create(OpCodes.Ldsfld, byPp.Field),
            Instruction.Create(OpCodes.Call, byPp.Read),
            Instruction.Create(OpCodes.Ldsfld, friends.Field),
            Instruction.Create(OpCodes.Call, friends.Read),
            Instruction.Create(OpCodes.Newobj, runtime.NewSaved),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static MethodDef AddStart(
        Weaver weaver,
        MenuCalls runtime,
        SongSelectParts songSelect,
        MenuParts menus,
        MethodDef saved,
        MethodDef show)
    {
        MethodDef start = NewSongSelectMethod(StartName, MethodSig.CreateInstance(weaver.Module.CorLibTypes.Void));
        return weaver.Add(songSelect.SongSelect, start, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Call, saved),
            Instruction.Create(OpCodes.Call, menus.FullyOffline),
            Instruction.Create(OpCodes.Call, runtime.AtStart),
            Instruction.Create(OpCodes.Call, show),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.Layer),
            Instruction.Create(OpCodes.Call, runtime.AddFriendsButton),
            Instruction.Create(OpCodes.Ret),
        });
    }

    // Before every leaderboard refresh. The leaderboard can refresh before the menus are made.
    private static MethodDef AddSync(
        Weaver weaver,
        MenuCalls runtime,
        SongSelectParts songSelect,
        LeaderboardParts leaderboard,
        OnlineFetchParts fetch,
        MenuParts menus,
        MethodDef saved,
        MethodDef show)
    {
        ICorLibTypes types = weaver.Module.CorLibTypes;
        MethodDef sync = NewSongSelectMethod(SyncName, MethodSig.CreateInstance(types.Void));
        Local status = sync.Body.Variables.Add(new Local(types.Int32));
        Local beatmapId = sync.Body.Variables.Add(new Local(types.Int32));
        sync.Body.InitLocals = true;
        Instruction decide = Instruction.Create(OpCodes.Ldarg_0);
        Instruction done = Instruction.Create(OpCodes.Ret);
        return weaver.Add(songSelect.SongSelect, sync, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.Shown),
            Instruction.Create(OpCodes.Brfalse, done),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Brfalse, decide),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, leaderboard.MapStatus),
            Instruction.Create(OpCodes.Stloc, status),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldfld, fetch.BeatmapIdOfMap),
            Instruction.Create(OpCodes.Stloc, beatmapId),
            decide,
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.Shown),
            Instruction.Create(OpCodes.Call, saved),
            Instruction.Create(OpCodes.Call, leaderboard.CurrentMap),
            Instruction.Create(OpCodes.Ldnull),
            Instruction.Create(OpCodes.Cgt_Un),
            Instruction.Create(OpCodes.Ldloc, status),
            Instruction.Create(OpCodes.Ldloc, beatmapId),
            Instruction.Create(OpCodes.Call, menus.FullyOffline),
            Instruction.Create(OpCodes.Call, runtime.OnMap),
            Instruction.Create(OpCodes.Call, show),
            done,
        });
    }

    // Applies the answer. It is remembered first, because saving neki's ranking can refresh the leaderboard.
    private static MethodDef AddShow(
        Weaver weaver, MenuCalls runtime, SongSelectParts songSelect, MenuParts menus, MethodDef fill)
    {
        MethodDef show = NewSongSelectMethod(
            ShowName, MethodSig.CreateInstance(weaver.Module.CorLibTypes.Void, runtime.Menus));
        show.ParamDefs.Add(new ParamDefUser("menus", 1));
        Instruction scopes = Instruction.Create(OpCodes.Ldarg_1);
        Instruction sorts = Instruction.Create(OpCodes.Ldarg_1);
        Instruction done = Instruction.Create(OpCodes.Ret);
        return weaver.Add(songSelect.SongSelect, show, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Stfld, menus.Shown),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Callvirt, runtime.SavesRanking),
            Instruction.Create(OpCodes.Brfalse, scopes),
            Instruction.Create(OpCodes.Ldsfld, songSelect.RankingSetting),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Callvirt, runtime.RankingToSave),
            Instruction.Create(OpCodes.Callvirt, menus.RankingSettingSet),
            scopes,
            Instruction.Create(OpCodes.Callvirt, runtime.Scopes),
            Instruction.Create(OpCodes.Brfalse, sorts),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, songSelect.RankingDropdown),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Callvirt, runtime.Scopes),
            Instruction.Create(OpCodes.Call, fill),
            sorts,
            Instruction.Create(OpCodes.Callvirt, runtime.Sorts),
            Instruction.Create(OpCodes.Brfalse, done),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.SortMenu),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Callvirt, runtime.Sorts),
            Instruction.Create(OpCodes.Call, fill),
            done,
        });
    }

    // Puts every offered item in a menu and selects one.
    private static MethodDef AddFill(Weaver weaver, MenuCalls runtime, SongSelectParts songSelect)
    {
        ICorLibTypes types = weaver.Module.CorLibTypes;
        MethodDef fill = new MethodDefUser(
            FillName,
            MethodSig.CreateStatic(types.Void, songSelect.RankingDropdown.FieldType, runtime.Offer),
            MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig)
        {
            Body = new CilBody { InitLocals = true },
        };
        fill.ParamDefs.Add(new ParamDefUser("menu", 1));
        fill.ParamDefs.Add(new ParamDefUser("offer", 2));
        Local place = fill.Body.Variables.Add(new Local(types.Int32));
        Instruction next = Instruction.Create(OpCodes.Ldarg_0);
        Instruction more = Instruction.Create(OpCodes.Ldloc, place);
        return weaver.Add(songSelect.SongSelect, fill, new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Callvirt, songSelect.DropdownClear),
            Instruction.Create(OpCodes.Br, more),
            next,
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldloc, place),
            Instruction.Create(OpCodes.Callvirt, runtime.Label),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldloc, place),
            Instruction.Create(OpCodes.Callvirt, runtime.Value),
            Instruction.Create(OpCodes.Box, songSelect.RankingEnum),
            Instruction.Create(OpCodes.Callvirt, songSelect.DropdownAdd),
            Instruction.Create(OpCodes.Pop),
            Instruction.Create(OpCodes.Ldloc, place),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Add),
            Instruction.Create(OpCodes.Stloc, place),
            more,
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Callvirt, runtime.Count),
            Instruction.Create(OpCodes.Blt, next),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Callvirt, runtime.Selected),
            Instruction.Create(OpCodes.Box, songSelect.RankingEnum),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Callvirt, songSelect.DropdownSelect),
            Instruction.Create(OpCodes.Pop),
            Instruction.Create(OpCodes.Ret),
        });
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

    // neki saves the picked value as its ranking and fetches scores. The pick now comes from both menus,
    // is saved in three settings, and may only need the scores neki already has.
    private static void SavePick(
        Weaver weaver,
        MenuCalls runtime,
        SongSelectParts songSelect,
        MenuParts menus,
        NekiSetting byPp,
        NekiSetting friends,
        MethodDef saved)
    {
        WovenMethod handler = weaver.Into(songSelect.OnRankingPicked);
        Local picked = handler.AddLocal(runtime.Saved);
        Instruction nekiPick = handler.Code.Only(instruction => instruction.OpCode == OpCodes.Unbox_Any);
        handler.After(nekiPick, Jumps.SkipNewCode, new[]
        {
            Instruction.Create(OpCodes.Pop),
            Instruction.Create(OpCodes.Ldsfld, byPp.Field),
            Instruction.Create(OpCodes.Ldloc, picked),
            Instruction.Create(OpCodes.Callvirt, runtime.ByPp),
            Instruction.Create(OpCodes.Callvirt, byPp.Write),
            Instruction.Create(OpCodes.Ldsfld, friends.Field),
            Instruction.Create(OpCodes.Ldloc, picked),
            Instruction.Create(OpCodes.Callvirt, runtime.Friends),
            Instruction.Create(OpCodes.Callvirt, friends.Write),
            Instruction.Create(OpCodes.Ldloc, picked),
            Instruction.Create(OpCodes.Callvirt, runtime.Ranking),
        });

        Instruction nekiStart = handler.First;
        handler.AtStart(new[]
        {
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, songSelect.RankingDropdown),
            Instruction.Create(OpCodes.Ldfld, songSelect.DropdownPick),
            Instruction.Create(OpCodes.Unbox_Any, songSelect.RankingEnum),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld, menus.SortMenu),
            Instruction.Create(OpCodes.Ldfld, songSelect.DropdownPick),
            Instruction.Create(OpCodes.Unbox_Any, songSelect.RankingEnum),
            Instruction.Create(OpCodes.Call, runtime.Pick),
            Instruction.Create(OpCodes.Stloc, picked),
            Instruction.Create(OpCodes.Call, saved),
            Instruction.Create(OpCodes.Ldloc, picked),
            Instruction.Create(OpCodes.Call, runtime.OnlyResorts),
            Instruction.Create(OpCodes.Brfalse, nekiStart),
            Instruction.Create(OpCodes.Ldsfld, byPp.Field),
            Instruction.Create(OpCodes.Ldloc, picked),
            Instruction.Create(OpCodes.Callvirt, runtime.ByPp),
            Instruction.Create(OpCodes.Callvirt, byPp.Write),
            Instruction.Create(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldc_I4_1),
            Instruction.Create(OpCodes.Call, songSelect.Refresh),
            Instruction.Create(OpCodes.Ret),
        });
    }

    private static MethodDef NewSongSelectMethod(string name, MethodSig signature)
    {
        MethodAttributes attributes = MethodAttributes.Private | MethodAttributes.HideBySig;
        return new MethodDefUser(name, signature, attributes) { Body = new CilBody() };
    }
}
