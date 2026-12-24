using NekiPlus.Runtime.Places;
using Xunit;

namespace NekiPlus.Tests.Places;

public sealed class PlaceSearchTests
{
    private readonly FakeMap map = new();

    private static PlaceQuestion Question(long points)
    {
        return new PlaceQuestion(42, 0, points, FakeMap.Total, new KnownPlace(FakeMap.PointsAt(100), 100));
    }

    private int Find(long points)
    {
        return new PlaceSearch(map.Get).Find(Question(points));
    }

    [Fact]
    public void Two_near_players_give_the_place_and_end_the_search()
    {
        map.ListStarts["NF"] = 1_000;

        int place = Find(FakeMap.PointsAt(1_305));

        Assert.Equal(1_300, place);
        Assert.Equal(3, map.Asked.Count);
    }

    [Fact]
    public void Without_near_players_every_mod_list_is_asked_once()
    {
        Find(FakeMap.PointsAt(20_000));

        Assert.Equal(8, map.Asked.Distinct().Count());
        Assert.Equal(8, map.Asked.Count);
    }

    [Fact]
    public void Without_any_other_player_the_line_goes_from_place_100_to_the_last()
    {
        int half = Find(FakeMap.PointsAt(100) / 2);

        Assert.Equal(25_000, half);
    }

    [Fact]
    public void A_player_who_did_better_with_other_mods_counts_on_the_side_of_their_best()
    {
        string Get(string url)
        {
            return url.Contains("/users/")
                ? "{\"position\":500,\"score\":{\"score\":60000}}"
                : "{\"scores\":[{\"score\":9000,\"user_id\":5}]}";
        }

        int place = new PlaceSearch(Get).Find(Question(30_000));

        Assert.Equal(25_000, place);
    }

    [Fact]
    public void A_player_whose_score_is_gone_is_skipped()
    {
        map.ListStarts["NF"] = 1_000;

        int place = new PlaceSearch(url => url.Contains("/users/") ? "{\"scores\":[]}" : map.Get(url))
            .Find(Question(50_000));

        Assert.Equal(25_000, place);
    }

    [Fact]
    public void More_points_never_give_a_worse_place()
    {
        map.ListStarts["NF"] = 400;
        map.ListStarts["EZ"] = 3_000;

        int[] places = Enumerable.Range(1, 60).Select(step => Find(step * 1_600L)).ToArray();

        Assert.Equal(places.OrderByDescending(place => place), places);
    }

    [Theory]
    [InlineData(1_284, 1_300)]
    [InlineData(101, 101)]
    [InlineData(100, 101)]
    [InlineData(49_990, 50_000)]
    public void A_place_has_two_digits_and_stays_between_101_and_the_total(int real, int shown)
    {
        KnownPlace exact = new(7, real);

        Assert.Equal(shown, PlaceGuess.Between(Question(7), exact, exact));
        Assert.True(shown <= FakeMap.Total);
    }

    [Fact]
    public void The_text_has_the_mark_and_the_total()
    {
        Assert.Equal(
            string.Format("#{0:#,0} of {1:#,0}", 1_300, 10_972), PlaceGuess.Text(1_300, 10_972));
    }
}
