using System;
using System.Collections.Generic;
using System.Linq;

namespace NekiPlus.Runtime.Places
{
    // osu! lists only the top 100 of a map, but also a top 100 for each set of mods. Those hold players from
    // far below the global top 100, and osu! tells any player's real place.
    public sealed class PlaceSearch
    {
        // Two players this near to the score are close enough to stop asking for more lists.
        private const double CloseEnough = 0.1;

        // The lists with the lowest scores come first, because most asked scores are low.
        private static readonly string[][] ModLists =
        {
            new[] { "NF" },
            new[] { "EZ" },
            new[] { "HR" },
            new[] { "DT" },
            new[] { "HD", "DT" },
            new[] { "NM" },
            new[] { "HD", "HR" },
            new[] { "HD" },
        };

        private readonly Func<string, string> get;

        public PlaceSearch(Func<string, string> get)
        {
            this.get = get;
        }

        public int Find(PlaceQuestion question)
        {
            PlayerScore? better = null;
            PlayerScore? worse = null;
            Dictionary<long, long> bestOfPlayer = new Dictionary<long, long>();
            foreach (string[] mods in ModLists)
            {
                foreach (PlayerScore score in PlaceRequest.ReadTop(get(PlaceRequest.TopUrl(question, mods))))
                {
                    bestOfPlayer.TryGetValue(score.PlayerId, out long known);
                    bestOfPlayer[score.PlayerId] = Math.Max(known, score.Points);
                }
                better = Nearest(bestOfPlayer, points => points >= question.Points, question.Points);
                worse = Nearest(bestOfPlayer, points => points < question.Points, question.Points);
                if (AreClose(better, worse, question.Points))
                {
                    break;
                }
            }
            return Guess(question, better, worse);
        }

        private static PlayerScore? Nearest(
            Dictionary<long, long> bestOfPlayer, Func<long, bool> isOnSide, long points)
        {
            return bestOfPlayer
                .Where(player => isOnSide(player.Value))
                .OrderBy(player => Math.Abs(player.Value - points))
                .Select(player => new PlayerScore(player.Key, player.Value))
                .FirstOrDefault();
        }

        private static bool AreClose(PlayerScore? better, PlayerScore? worse, long points)
        {
            return better != null && worse != null && better.Points - worse.Points <= CloseEnough * points;
        }

        // A player's best score can be in a list that was not asked for, so its own answer decides its side.
        private int Guess(PlaceQuestion question, PlayerScore? better, PlayerScore? worse)
        {
            List<KnownPlace> known = new List<KnownPlace>
            {
                question.LastListed,
                new KnownPlace(0, question.Total),
            };
            foreach (PlayerScore? player in new[] { better, worse })
            {
                KnownPlace? place = player == null || player.Points >= question.LastListed.Points
                    ? null
                    : PlaceRequest.ReadPlace(get(PlaceRequest.PlaceUrl(question, player.PlayerId)));
                if (place != null)
                {
                    known.Add(place);
                }
            }
            return PlaceGuess.Between(
                question,
                known.Where(place => place.Points >= question.Points).OrderBy(place => place.Points).First(),
                known.Where(place => place.Points < question.Points).OrderBy(place => place.Points).Last());
        }
    }
}
