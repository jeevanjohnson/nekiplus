using System.Globalization;
using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class RowTextTests
{
    private const string NekiLine = "Score: 81,328,600 (2,147x)";
    private const string NekiSide = "HDDT\n99.79%\n222pp";

    private sealed class FakeScore : INekiScore
    {
        public long OnlineId => 1;
        public long Points => 81_328_600;
        public int Combo => 2147;

        public string Player => "";

        public long PlayerId => 0;

        public int Mode => 0;

        public INekiScore CopyAtRank(int rank)
        {
            return this;
        }
    }

    private readonly FakeScore score = new();

    private Dictionary<FakeScore, double> WithPp()
    {
        return new Dictionary<FakeScore, double> { [score] = 221.6 };
    }

    [Fact]
    public void Hidden_score_puts_pp_on_the_score_line_and_takes_it_off_the_side()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            Assert.Equal("pp: 222 (2,147x)", RowText.ScoreLine(NekiLine, WithPp(), score, showScore: false));
            Assert.Equal("HDDT\n99.79%", RowText.SideText(NekiSide, WithPp(), score, showScore: false));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void Shown_score_keeps_neki_text()
    {
        Assert.Equal(NekiLine, RowText.ScoreLine(NekiLine, WithPp(), score, showScore: true));
        Assert.Equal(NekiSide, RowText.SideText(NekiSide, WithPp(), score, showScore: true));
    }

    [Fact]
    public void Rows_without_pp_keep_neki_text()
    {
        Dictionary<FakeScore, double> none = new();

        Assert.Equal(NekiLine, RowText.ScoreLine(NekiLine, none, score, showScore: false));
        Assert.Equal("HDDT\n99.79%\n-", RowText.SideText("HDDT\n99.79%\n-", none, score, showScore: false));
    }
}
