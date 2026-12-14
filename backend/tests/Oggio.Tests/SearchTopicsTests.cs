using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class SearchTopicsTests
{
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
