// Acceptance Test
// Traces to: L2-060
// Description: Verify interest keywords match whole words, field boundaries and Unicode within work limits.
using Oggio.Domain;

namespace Oggio.Tests;

public class InterestMatcherTests
{
    [Fact]
    public void LongerFieldsRequireExplicitPhrasesAndHaveWorkLimits()
    {
        var matcher = new InterestMatcher(["Games"], new Dictionary<string, string[]>
        {
            ["Games"] = ["table games"]
        }, includeName: false);
        Assert.Empty(matcher.InFields(["Games", "a table", "games", "suitable games"]));
        Assert.Empty(matcher.InFields([new string(' ', 2050) + "table games"]));
        Assert.Empty(matcher.InFields(Enumerable.Repeat("Unrelated", 16).Append("table games")));
        Assert.Equal(["Games"], matcher.InFields(["Play TABLE-games all afternoon."]));
    }

    [Fact]
    public void PhrasesRespectFieldAndWordBoundariesAndUnicode()
    {
        var matcher = new InterestMatcher(["Board games", "Crafts", "Musique"],
            new Dictionary<string, string[]> { ["Musique"] = ["récital"] });
        var show = new Listing("Cafe RE\u0301CITAL on board", default, default, "Hall",
            0, 0, "https://example.org/", null, 0, 120, [], null, Category: "games",
            Provider: "Crafts") { Tags = ["aircrafts", "x-board", "games"] };
        Assert.Equal(["Musique"], matcher.Match(show));
        Assert.Equal(["Board games", "Crafts"], matcher.Match(show with
        {
            Title = "Try BOARD-GAMES", Tags = ["paper crafts"]
        }));
    }
}
