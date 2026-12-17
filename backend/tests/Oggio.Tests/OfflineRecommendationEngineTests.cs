// Acceptance Test
// Traces to: L2-318, L2-319
// Description: Fixed rules score how alike two events are, keep variety and say why. A fact nobody knows scores nothing.
using Oggio.Application.Recommendations;
using Oggio.Domain;

namespace Oggio.Tests;

public sealed class OfflineRecommendationEngineTests
{
    private static readonly DateOnly Saturday = new(2026, 12, 19);

    // Nothing in common with the seed below and nothing known, so every test adds the one fact it is about.
    private static SimilarEvent Event(string title = "Other", string venue = "Elsewhere", string? place = null, int days = 30,
        string[]? interests = null, string? category = null, decimal? price = null, int min = 0, int max = 99,
        string? provider = null, int? score = null)
    {
        var day = Saturday.AddDays(days);
        var start = new DateTimeOffset(day.ToDateTime(new(15, 0)), TimeSpan.Zero);
        return SimilarEvent.From(new(title, start, start.AddHours(1), venue, 43.65, -79.38, "https://example.org", price, min, max,
            interests ?? [], null, Category: category, Provider: provider), place, day) with { Score = score };
    }

    private static readonly SimilarEvent Seed = Event("Farm feeding time", "Riverdale Farm", "Toronto", 0, ["Animals"], "Family play", 5, 3, 10, "City farms");

    private static Recommendation One(SimilarEvent candidate, SimilarEvent? seed = null) =>
        Assert.Single(OfflineRecommendationEngine.Rank(seed ?? Seed, [candidate], 15));

    [Fact]
    public void NothingInCommonAndNothingKnownScoresNothing()
    {
        var only = One(Event());
        Assert.Equal((0, "You might like it"), (only.Score, only.Reason));
        Assert.Empty(only.Signals);
        Assert.Equal("similar-events-v1", OfflineRecommendationEngine.Name);
    }

    // L2-318: each row of the table of signals.
    public static TheoryData<string, int, string[]> Signals() => new()
    {
        { "activity", 34, ["activity"] }, { "related", 14, [] }, { "ages", 14, ["ages"] }, { "ages apart", -20, [] },
        { "ages touch", 0, [] }, { "venue", 10, ["venue"] }, { "place", 10, ["nearby"] }, { "organiser", 6, ["organiser"] },
        { "two days", 10, ["soon"] }, { "three days", 5, [] }, { "seven days", 1, [] }, { "eight days", 0, [] },
        { "price", 6, ["price"] }, { "price apart", 0, [] }, { "free", 0, [] }, { "popular", 17, ["popular"] }, { "scored", 7, [] }
    };

    [Theory, MemberData(nameof(Signals))]
    public void EachSignalAddsItsPoints(string fact, int points, string[] signals)
    {
        var found = One(fact switch
        {
            "activity" => Event(interests: ["Animals"]),
            "related" => Event(interests: ["Nature walks"]),
            "ages" => Event(min: 8, max: 14),
            "ages apart" => Event(min: 11, max: 14),
            "ages touch" => Event(min: 9, max: 14),
            // The same venue is not also "nearby".
            "venue" => Event(venue: "riverdale  farm", place: "Toronto"),
            "place" => Event(place: "Toronto"),
            "organiser" => Event(provider: "City Farms"),
            "two days" => Event(days: 2),
            "three days" => Event(days: 3),
            "seven days" => Event(days: 7),
            "eight days" => Event(days: 8),
            "price" => Event(price: 7),
            "price apart" => Event(price: 7.01m),
            "free" => Event(price: 0),
            "popular" => Event(score: 88),
            _ => Event(score: 70)
        });
        Assert.Equal(points, found.Score);
        Assert.Equal(signals, found.Signals);
    }

    [Fact]
    public void AListingsCategoryStandsInForAnEventWithNoActivity()
    {
        var seed = Event("Open gym", "Arena", "Toronto", 0, category: "Games & Sports, Youth");
        var same = One(Event(category: "games & sports, family"), seed);
        Assert.Equal((34, "More games & sports"), (same.Score, same.Reason));
        Assert.Equal(0, One(Event(category: "Youth"), seed).Score);
        // Where both have an activity, the category says nothing.
        Assert.Equal(0, One(Event(interests: ["Swimming"], category: "Family play")).Score);
    }

    // L2-319 criterion 1 and 2, in order: each candidate also has every later signal it can.
    [Fact]
    public void TheReasonIsTheFirstThatIsTrue()
    {
        Assert.Equal("Also at Riverdale Farm", One(Event(venue: "Riverdale Farm", place: "Toronto", days: 0, interests: ["Animals"], provider: "City farms", score: 90)).Reason);
        Assert.Equal("More animals in Toronto", One(Event(place: "Toronto", days: 0, interests: ["Animals"], provider: "City farms", score: 90)).Reason);
        Assert.Equal("More animals", One(Event(days: 0, interests: ["Animals"], provider: "City farms", score: 90)).Reason);
        Assert.Equal("Also by City farms", One(Event(place: "Toronto", days: 0, provider: "City farms", score: 90)).Reason);
        Assert.Equal("Nearby in Toronto", One(Event(place: "Toronto", days: 0, score: 90)).Reason);
        Assert.Equal("Same weekend", One(Event(days: 1, score: 90)).Reason);
        Assert.Equal("Families love it", One(Event(days: 2, score: 90)).Reason);
        Assert.Equal("You might like it", One(Event(days: 2)).Reason);
        Assert.Equal("More books & stories", One(Event(interests: ["Books"]), Event("Tales", "Library", interests: ["Books"])).Reason);
    }

    // L2-318 criteria 4 to 6.
    [Fact]
    public void TheBestComeFirstWithOneSessionEachAndFourToAVenue()
    {
        var best = Event("Goat walk", "Meadow", days: 2, interests: ["Animals"]);
        SimilarEvent[] pool =
        [
            Event("Last"), Event("Goat walk", "Meadow", days: 9, interests: ["Animals"]), best,
            Event("Goat walk", "Other meadow", days: 2, interests: ["Animals"]),
            .. Enumerable.Range(0, 6).Select(n => Event("Barn " + n, "Barn", days: 20 + n, interests: ["Animals"]))
        ];
        var row = OfflineRecommendationEngine.Rank(Seed, pool, 15);
        Assert.Equal(["Goat walk/Meadow", "Goat walk/Other meadow", "Barn 0/Barn", "Barn 1/Barn", "Barn 2/Barn", "Barn 3/Barn", "Last/Elsewhere"],
            row.Select(x => $"{x.Event.Item.Title}/{x.Event.Item.Venue}"));
        Assert.Equal(best.Item.Start, row[0].Event.Item.Start);
        // Any order in gives the same order out.
        Assert.Equal(row.Select(x => x.Event.Id), OfflineRecommendationEngine.Rank(Seed, pool.AsEnumerable().Reverse(), 15).Select(x => x.Event.Id));
        Assert.Equal(3, OfflineRecommendationEngine.Rank(Seed, pool, 3).Length);
    }
}
