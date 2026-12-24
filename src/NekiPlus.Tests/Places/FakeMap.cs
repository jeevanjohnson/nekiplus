using System.Text.RegularExpressions;

namespace NekiPlus.Tests.Places;

// A map where place N has 10,000,000 / N points, and the player at place N has id N.
internal sealed class FakeMap
{
    public const int Total = 50_000;

    public List<string> Asked { get; } = new();

    // The first place of each mod list; a list holds every tenth player from there.
    public Dictionary<string, int> ListStarts { get; } = new();

    public static long PointsAt(int place)
    {
        return 10_000_000 / place;
    }

    public string Get(string url)
    {
        Asked.Add(url);
        Match player = Regex.Match(url, "/scores/users/(\\d+)\\?");
        if (player.Success)
        {
            int place = int.Parse(player.Groups[1].Value);
            return "{\"position\":" + place + ",\"score\":{\"id\":1," + Score(place) + "}}";
        }
        string mods = string.Concat(Regex.Matches(url, "mods\\[\\]=(\\w\\w)").Select(mod => mod.Groups[1].Value));
        IEnumerable<string> scores = ListStarts.TryGetValue(mods, out int start)
            ? Enumerable.Range(0, 100).Select(row => "{" + Score(start + row * 10) + "}")
            : Array.Empty<string>();
        return "{\"scores\":[" + string.Join(",", scores) + "],\"score_count\":7}";
    }

    private static string Score(int place)
    {
        return "\"score\":" + PointsAt(place) + ",\"statistics\":{\"count_300\":5},\"user_id\":" + place
            + ",\"user\":{\"id\":" + place + ",\"username\":\"p\"}";
    }
}
