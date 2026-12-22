using dnlib.DotNet;

namespace NekiAvatarPatch;

public sealed class RuntimeCalls
{
    private RuntimeCalls(ModuleDefMD module, ModuleDefMD runtime)
    {
        Pick = GameRuntime.Method(module, runtime, "RankingChoice", "Pick");
        IsPp = GameRuntime.Method(module, runtime, "RankingChoice", "IsPp");
        IsFriend = GameRuntime.Method(module, runtime, "RankingChoice", "IsFriend");
        OnlyResorts = GameRuntime.Method(module, runtime, "RankingChoice", "OnlyResorts");
        FetchedAs = GameRuntime.Method(module, runtime, "RankingChoice", "FetchedAs");
        ProfileTag = GameRuntime.Method(module, runtime, "ProfileBoards", "Tag");
        MenuVisible = GameRuntime.Method(module, runtime, "RankingMenu", "Visible");
        HasLeaderboard = GameRuntime.Method(module, runtime, "MapStatus", "HasLeaderboard");
        MenuOffline = GameRuntime.Method(module, runtime, "RankingMenu", "Offline");
        MenuScope = GameRuntime.Method(module, runtime, "RankingMenu", "Scope");
        MenuScopeOf = GameRuntime.Method(module, runtime, "RankingMenu", "ScopeOf");
        MenuSort = GameRuntime.Method(module, runtime, "RankingMenu", "Sort");
        MenuCombine = GameRuntime.Method(module, runtime, "RankingMenu", "Combine");
        MenuOffersPp = GameRuntime.Method(module, runtime, "RankingMenu", "OffersPp");
        MenuOffersMods = GameRuntime.Method(module, runtime, "RankingMenu", "OffersMods");
        MenuOffersPpMods = GameRuntime.Method(module, runtime, "RankingMenu", "OffersPpMods");
        Base = GameRuntime.Method(module, runtime, "RankingChoice", "Base");
        Shown = GameRuntime.Method(module, runtime, "RankingChoice", "Shown");
        GivesPp = GameRuntime.Method(module, runtime, "MapStatus", "GivesPp");
        PpOrderArrange = GameRuntime.Method(module, runtime, "PpOrder", "Arrange");
        NoteUnderRows = GameRuntime.Method(module, runtime, "LeaderboardNote", "UnderRows");
        NoteWhenEmpty = GameRuntime.Method(module, runtime, "LeaderboardNote", "WhenEmpty");
        RowScoreLine = GameRuntime.Method(module, runtime, "RowText", "ScoreLine");
        RowSideText = GameRuntime.Method(module, runtime, "RowText", "SideText");
        SectionsWithLast = GameRuntime.Method(module, runtime, "Sections", "WithLast");
        PoolClear = GameRuntime.Method(module, runtime, "PersonalBestPool", "Clear");
        PoolAdd = GameRuntime.Method(module, runtime, "PersonalBestPool", "Add");
        PoolOf = GameRuntime.Method(module, runtime, "PersonalBestPool", "Of");
        PersonalBestShow = GameRuntime.Method(module, runtime, "PersonalBest", "Show");
        WantsLocalPp = GameRuntime.Method(module, runtime, "PersonalBest", "WantsLocalPp");
    }

    public IMethod Pick { get; }
    public IMethod IsPp { get; }
    public IMethod IsFriend { get; }
    public IMethod OnlyResorts { get; }
    public IMethod FetchedAs { get; }
    public IMethod ProfileTag { get; }
    public IMethod MenuVisible { get; }
    public IMethod HasLeaderboard { get; }
    public IMethod MenuOffline { get; }
    public IMethod MenuScope { get; }
    public IMethod MenuScopeOf { get; }
    public IMethod MenuSort { get; }
    public IMethod MenuCombine { get; }
    public IMethod MenuOffersPp { get; }
    public IMethod MenuOffersMods { get; }
    public IMethod MenuOffersPpMods { get; }
    public IMethod Base { get; }
    public IMethod Shown { get; }
    public IMethod GivesPp { get; }
    public IMethod PpOrderArrange { get; }
    public IMethod NoteUnderRows { get; }
    public IMethod NoteWhenEmpty { get; }
    public IMethod RowScoreLine { get; }
    public IMethod RowSideText { get; }
    public IMethod SectionsWithLast { get; }
    public IMethod PoolClear { get; }
    public IMethod PoolAdd { get; }
    public IMethod PoolOf { get; }
    public IMethod PersonalBestShow { get; }
    public IMethod WantsLocalPp { get; }

    public static RuntimeCalls Import(ModuleDefMD module, ModuleDefMD runtime)
    {
        return new RuntimeCalls(module, runtime);
    }

    public static IMethod ForType(IMethod genericMethod, TypeDef typeArgument)
    {
        GenericInstMethodSig instance = new GenericInstMethodSig(typeArgument.ToTypeSig());
        return new MethodSpecUser((IMethodDefOrRef)genericMethod, instance);
    }
}
