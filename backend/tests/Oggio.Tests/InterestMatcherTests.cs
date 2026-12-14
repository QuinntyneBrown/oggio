using Oggio.Domain;

namespace Oggio.Tests;

public class InterestMatcherTests
{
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
