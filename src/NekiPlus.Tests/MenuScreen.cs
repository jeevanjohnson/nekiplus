using NekiPlus.Runtime;

namespace NekiPlus.Tests;

// Stands in for neki's song select: holds the settings and does what the menus' answers say.
public sealed class MenuScreen
{
    private const int Ranked = 4;
    private const int Loved = 7;
    private const int Graveyard = -2;
    private const int BeatmapId = 75;

    private RankingMenus shown;
    private MenuOffer scopes;
    private MenuOffer sorts;
    private int scope;
    private int sort;

    public MenuScreen(int ranking = RankingChoice.Top, bool byPp = false, bool friends = false, bool offline = false)
    {
        Saved = new SavedRanking(ranking, byPp, friends);
        Offline = offline;
        shown = RankingMenu.AtStart(Saved, offline);
        scopes = shown.Scopes!;
        sorts = shown.Sorts!;
        Show(shown);
        Fills = 0;
    }

    public SavedRanking Saved { get; private set; }

    public bool Offline { get; set; }

    // How many times a menu was filled since the start.
    public int Fills { get; private set; }

    public bool LastPickOnlyResorted { get; private set; }

    public string Scopes => Words(scopes, scope);

    public string Sorts => Words(sorts, sort);

    public void OpenRanked()
    {
        Open(Ranked, BeatmapId);
    }

    public void OpenLoved()
    {
        Open(Loved, BeatmapId);
    }

    public void OpenGraveyard()
    {
        Open(Graveyard, BeatmapId);
    }

    public void Open(int status, int beatmapId)
    {
        Show(RankingMenu.OnMap(shown, Saved, hasMap: true, status, beatmapId, Offline));
    }

    public void OpenNoMap()
    {
        Show(RankingMenu.OnMap(shown, Saved, hasMap: false, mapStatus: 0, beatmapId: 0, Offline));
    }

    public void PickScope(string label)
    {
        scope = ValueOf(scopes, label);
        SavePick();
    }

    public void PickSort(string label)
    {
        sort = ValueOf(sorts, label);
        SavePick();
    }

    private void SavePick()
    {
        SavedRanking picked = RankingMenu.Pick(scope, sort);
        LastPickOnlyResorted = RankingMenu.OnlyResorts(Saved, picked);
        Saved = picked;
    }

    private void Show(RankingMenus menus)
    {
        shown = menus;
        if (menus.SavesRanking)
        {
            Saved = new SavedRanking(menus.Ranking, Saved.ByPp, Saved.Friends);
        }
        if (menus.Scopes != null)
        {
            Fills++;
            scopes = menus.Scopes;
            scope = scopes.Selected;
        }
        if (menus.Sorts != null)
        {
            Fills++;
            sorts = menus.Sorts;
            sort = sorts.Selected;
        }
    }

    private static int ValueOf(MenuOffer offer, string label)
    {
        return offer.Value(Enumerable.Range(0, offer.Count).Single(place => offer.Label(place) == label));
    }

    // The items in order, with the selected one in brackets.
    private static string Words(MenuOffer offer, int selected)
    {
        return string.Join(" | ", Enumerable.Range(0, offer.Count).Select(place =>
            offer.Value(place) == selected ? $"[{offer.Label(place)}]" : offer.Label(place)));
    }
}
