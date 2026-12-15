using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class SearchTopicsTests
{
    [Theory]
    [InlineData("Films for families", "Arts", true, false)]
    [InlineData("Children’s filmstrip workshop", "Arts", false, false)]
    [InlineData("Community sing-along", "Recreation", false, true)]
    [InlineData("Singalong in the park", null, false, true)]
    [InlineData("Sing-a-long by the fire", "Books", false, true)]
    [InlineData("Winter sing-along", "Movies", true, false)]
    [InlineData("Singalong film", "Children", true, false)]
    [InlineData("A cappella afternoon", "Arts", false, true)]
    [InlineData("A single song", "Arts", false, false)]
    public void DistinguishesGroupSingingFromAFilmScreening(string title, string? category, bool movies, bool singing)
    {
        var item = new Listing(title, default, default, "Hall", 0, 0, "https://centre.example/programme",
            null, 0, 17, [], null, Category: category);
        var rows = SearchTopics.Include([item with { Interests = ["Movies"] }, item,
            item with { Interests = ["Live music"] }], LocalData.Load());
        Assert.DoesNotContain("Live music", rows[0].Interests);
        Assert.Equal(movies, rows[1].Interests.Contains("Movies"));
        Assert.Equal(singing, rows[1].Interests.Contains("Live music"));
        Assert.Contains("Live music", rows[2].Interests);
        Assert.Empty(item.Interests);
    }

    [Theory]
    [InlineData("Art and sensory play for toddlers", true)]
    [InlineData("Art & sensory table", true)]
    [InlineData("Sensory art in the park", true)]
    [InlineData("Make and explore through paper folding", true)]
    [InlineData("Introduction to printmaking", true)]
    [InlineData("Community art-making day", true)]
    [InlineData("Creative clay modelling", true)]
    [InlineData("Art history workshop", false)]
    [InlineData("Sensory friendly skate", false)]
    [InlineData("Film workshop for families", false)]
    public void DistinguishesHandsOnArtsFromGeneralArtsAndSensoryAccess(string title, bool making)
    {
        var item = new Listing(title, default, default, "Centre", 0, 0, "https://club.example/activity",
            null, 0, 17, [], null);
        var option = Assert.Single(SearchTopics.Include([item], LocalData.Load()));
        Assert.Equal(making, option.Interests.Contains("Crafts"));
    }

    [Fact]
    public void IdentifiesMusicAndMovementAndDanceStylesWithoutClassifyingEveryMovementAsPlay()
    {
        var item = new Listing("Music and Movement", default, default, "Club", 0, 0,
            "https://club.example/music", null, 0, 17, [], null);
        var rows = SearchTopics.Include([item, item with { Title = "Creative music & movement" },
            item with { Title = "Breakdance" }, item with { Title = "A social movement" }], LocalData.Load());
        Assert.Equal(["Play", "Dancing"], rows[0].Interests);
        Assert.Equal(rows[0].Interests, rows[1].Interests);
        Assert.Equal(["Dancing"], rows[2].Interests);
        Assert.Empty(rows[3].Interests);
    }

    [Fact]
    public void DistinguishesFoodWorkshopsFromGeneralDecorating()
    {
        var data = LocalData.Load();
        var item = new Listing("Try cake decorating", default, default, "Club", 0, 0,
            "https://club.example/bake", null, 0, 17, [], null);
        var rows = SearchTopics.Include([item, item with { Title = "Try bread-making" },
            item with { Title = "Room decorating" }], data);
        Assert.Contains("Cooking", rows[0].Interests);
        Assert.Contains("Cooking", rows[1].Interests);
        Assert.DoesNotContain("Cooking", rows[2].Interests);
    }

    [Fact]
    public void LocalSearchCanFindMoreTopicsWithoutChangingSetupOrStoredInterests()
    {
        var data = LocalData.Load();
        var query = LineupOptions.Parse(["--interests", "skating,hockey,board games"], data)!;
        Assert.Equal(["Skating", "Hockey", "Board games"], query.Interests);
        Assert.DoesNotContain("Skating", data.Interests);

        var item = new Listing("Family skate", default, default, "Gym", 0, 0, "https://example.org/",
            0, 2, 8, [], null) { Tags = ["chess"] };
        var result = SearchTopics.Include([item, item with { Title = "SHINNY" },
            item with { Title = "Try chess", Interests = ["Books"] }, item with { Title = "Chessboard" }], data);
        Assert.Equal(["Skating"], result[0].Interests);
        Assert.Equal(["Hockey"], result[1].Interests);
        Assert.Equal(["Books", "Board games"], result[2].Interests);
        Assert.Empty(result[3].Interests);
        Assert.Empty(item.Interests);
    }
}
