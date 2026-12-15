// Acceptance Test
// Traces to: L2-060
// Description: Verify search topics map to catalogue interests.
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class SearchTopicsTests
{
    [Theory]
    [InlineData("Saturday bingo", "Games and sports", "Board games", true)]
    [InlineData("Beginner cribbage", "Tabletop", "Board games", true)]
    [InlineData("Bingo scavenger hunt", "Nature", "Board games", false)]
    [InlineData("Trading card game", "Games & sports", "Board games", true)]
    [InlineData("Deck building", "Home improvement", "Board games", false)]
    [InlineData("Magic show", "Culture, arts & entertainment", "Theatre", true)]
    [InlineData("The travelling illusionist", "Performing arts", "Theatre", true)]
    [InlineData("Movie magic", "Culture, arts & entertainment", "Theatre", false)]
    [InlineData("Learn a magician's trick", "Workshop", "Theatre", false)]
    public void InterpretsActivityNamesInTheirPublishedCategory(string name, string category, string interest, bool expected)
    {
        var listing = new Listing(name, default, default, "Club", 0, 0, "https://programme.example/show",
            null, 0, 17, [], null, Category: category);
        Assert.Equal(expected, SearchTopics.Include([listing], LocalData.Load()).Single().Interests.Contains(interest));
    }

    [Fact]
    public void TwoFieldsMustIndependentlySupportTheSameConfiguredInterest()
    {
        var data = new Catalog([], [])
        {
            SearchContexts = new() { ["Weaving"] = new(["loom"], ["studio"]), ["History"] = new(["map"], ["archive"]) }
        };
        Assert.Contains("History", SearchTopics.Choices(data));
        var item = new Listing("A map", default, default, "School", 0, 0, "https://site.example/map",
            null, 0, 17, [], null, Category: "Studio");
        var rows = SearchTopics.Include([item, item with { Category = "Archive" },
            item with { Title = "Loom" }, item with { Title = "Map and archive", Category = null },
            item with { Title = "Bloom", Category = "Studio" }, item with { Title = "Drawing", Category = "Map archive" }], data);
        Assert.Empty(rows[0].Interests);
        Assert.Equal(["History"], rows[1].Interests);
        Assert.Equal(["Weaving"], rows[2].Interests);
        Assert.All(rows.Skip(3), row => Assert.Empty(row.Interests));
    }

    [Theory]
    [InlineData("Furry visitors", "Science and engineering", true)]
    [InlineData("Furry visitors", "Crafts and hobbies", false)]
    [InlineData("Beaks and talons", "Natural history", true)]
    [InlineData("Scaly neighbours", "Nature & the environment", true)]
    [InlineData("Meet the therapy dog", "Wellness", true)]
    [InlineData("The Golden Talons", "Sports", false)]
    [InlineData("Photography with a feathered brush", "Digital art", false)]
    [InlineData("Four seasons", "Science and engineering", false)]
    public void AnimalTraitsNeedContextWhileExplicitAnimalVisitsStandAlone(string name, string category, bool animal)
    {
        var listing = new Listing(name, default, default, "Club", 0, 0, "https://programme.example/show",
            null, 0, 17, [], null, Category: category);
        Assert.Equal(animal, SearchTopics.Include([listing], LocalData.Load()).Single().Interests.Contains("Animals"));
    }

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
