using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class MapStatusTests
{
    [Theory]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(7, false)]
    [InlineData(2, false)]
    [InlineData(0, false)]
    public void Only_ranked_and_approved_maps_give_pp(int status, bool givesPp)
    {
        Assert.Equal(givesPp, MapStatus.GivesPp(status));
    }
}
