using System.Collections.Generic;

namespace NekiPlus.Runtime
{
    public static class RowText
    {
        public static string ScoreLine<TScore>(
            string nekiLine,
            Dictionary<TScore, double> shownPp,
            TScore score,
            bool showScore)
            where TScore : class, INekiScore
        {
            if (showScore || !shownPp.TryGetValue(score, out double pp))
            {
                return nekiLine;
            }
            return string.Format("pp: {0:#,0} ({1:#,0}x)", pp, score.Combo);
        }

        // neki puts the pp on the last line of the side text; it moves to the score line instead.
        public static string SideText<TScore>(
            string nekiText,
            Dictionary<TScore, double> shownPp,
            TScore score,
            bool showScore)
            where TScore : class, INekiScore
        {
            int lastLine = nekiText.LastIndexOf('\n');
            bool movesPp = !showScore && shownPp.ContainsKey(score) && lastLine >= 0;
            return movesPp ? nekiText.Substring(0, lastLine) : nekiText;
        }
    }
}
