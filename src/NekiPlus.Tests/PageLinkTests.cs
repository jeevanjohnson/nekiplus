using NekiPlus.Runtime;
using Xunit;

namespace NekiPlus.Tests;

public sealed class PageLinkTests
{
    private const string Page = "https://osu.ppy.sh/users/2/osu";

    private readonly List<string> problems = new();

    [Fact]
    public void Opens_the_page_without_a_message()
    {
        List<string> opened = new();

        PageLink.Open(Page, opened.Add, problems.Add);

        Assert.Equal(new[] { Page }, opened);
        Assert.Empty(problems);
    }

    [Fact]
    public void A_browser_that_will_not_open_only_shows_a_message()
    {
        PageLink.Open(Page, _ => throw new InvalidOperationException(), problems.Add);

        Assert.Equal(new[] { "could not open the link." }, problems);
    }
}
