using dnlib.DotNet;

namespace NekiAvatarPatch;

// The runtime's ranking menu decisions, as the woven code calls them.
public sealed class MenuCalls
{
    public MenuCalls(Weaver weaver)
    {
        Saved = TypeOf(weaver, "SavedRanking");
        NewSaved = weaver.Runtime("SavedRanking", ".ctor");
        Ranking = weaver.Runtime("SavedRanking", "get_Ranking");
        ByPp = weaver.Runtime("SavedRanking", "get_ByPp");
        Friends = weaver.Runtime("SavedRanking", "get_Friends");
        AtStart = weaver.Runtime("RankingMenu", "AtStart");
        OnMap = weaver.Runtime("RankingMenu", "OnMap");
        Pick = weaver.Runtime("RankingMenu", "Pick");
        OnlyResorts = weaver.Runtime("RankingMenu", "OnlyResorts");
        Menus = TypeOf(weaver, "RankingMenus");
        SavesRanking = weaver.Runtime("RankingMenus", "get_SavesRanking");
        RankingToSave = weaver.Runtime("RankingMenus", "get_Ranking");
        Scopes = weaver.Runtime("RankingMenus", "get_Scopes");
        Sorts = weaver.Runtime("RankingMenus", "get_Sorts");
        Offer = TypeOf(weaver, "MenuOffer");
        Count = weaver.Runtime("MenuOffer", "get_Count");
        Label = weaver.Runtime("MenuOffer", "Label");
        Value = weaver.Runtime("MenuOffer", "Value");
        Selected = weaver.Runtime("MenuOffer", "get_Selected");
        AddFriendsButton = weaver.Runtime("Rendering.Ui.ClientHost", "AddFriendsButton");
    }

    public TypeSig Saved { get; }
    public IMethod NewSaved { get; }
    public IMethod Ranking { get; }
    public IMethod ByPp { get; }
    public IMethod Friends { get; }
    public IMethod AtStart { get; }
    public IMethod OnMap { get; }
    public IMethod Pick { get; }
    public IMethod OnlyResorts { get; }
    public TypeSig Menus { get; }
    public IMethod SavesRanking { get; }
    public IMethod RankingToSave { get; }
    public IMethod Scopes { get; }
    public IMethod Sorts { get; }
    public TypeSig Offer { get; }
    public IMethod Count { get; }
    public IMethod Label { get; }
    public IMethod Value { get; }
    public IMethod Selected { get; }
    public IMethod AddFriendsButton { get; }

    private static TypeSig TypeOf(Weaver weaver, string name)
    {
        return weaver.Module.Import(weaver.RuntimeType(name)).ToTypeSig();
    }
}
