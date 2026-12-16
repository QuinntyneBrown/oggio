// Acceptance Test
// Traces to: L2-141, L2-142
// Description: Each fixed rule and signal chooses, orders and names its events from one household's answers.
using Oggio.Domain;

namespace Oggio.Tests;

public class CarouselRuleTests
{
    private static readonly TimeZoneInfo Toronto = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
    // 10:00 at home.
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);

    private static RankedOuting Outing(string title, int hour, int minutes = 20, double score = 50,
        decimal? price = 5, DateTimeOffset? firstSeen = null, params string[] interests) =>
        new(new Listing(title, new(2026, 12, 18, hour + 5, 0, 0, TimeSpan.Zero),
            new(2026, 12, 18, hour + 5, 30, 0, TimeSpan.Zero), title + " hall", 43.65, -79.38,
            "https://example.org/" + title, price, 0, 120, interests, Now) { FirstSeen = firstSeen },
            minutes, score, true, "Verified", null, null, null);

    private static readonly RankedOuting[] Today =
    [
        Outing("Early", 11, minutes: 16, price: 0, firstSeen: Now.AddHours(-23)),
        Outing("Noon", 12, minutes: 15, price: 0, firstSeen: Now.AddHours(-1)),
        Outing("Late", 16, minutes: 5, firstSeen: Now.AddHours(-25)),
        Outing("Night", 17, minutes: 30)
    ];

    private static string[] Titles(IEnumerable<RankedOuting> events) => [.. events.Select(x => x.Event.Title)];

    [Theory]
    [InlineData("thisMorning", "Early")]
    [InlineData("thisAfternoon", "Noon,Late")]
    [InlineData("thisEvening", "Night")]
    [InlineData("free", "Noon,Early")]
    [InlineData("closeToHome", "Late,Noon")]
    [InlineData("newOnOggio", "Noon,Early")]
    [InlineData("familyFavourites", "Night,Late")]
    public void EachRuleChoosesAndOrdersItsEvents(string rule, string titles)
    {
        var scores = new Dictionary<string, int> { ["Early"] = 84, ["Late"] = 85, ["Night"] = 90 };
        Assert.Equal(titles.Split(','), Titles(CarouselRules.Automatic(rule, Today, Now, Toronto,
            x => scores.TryGetValue(x.Event.Title, out var score) ? score : (int?)null)));
    }

    [Theory]
    [InlineData("thisMorning", 17)] // Noon at home.
    [InlineData("thisAfternoon", 22)]
    public void ATimeRuleIsLeftOutAfterItsWindow(string rule, int utcHour) =>
        Assert.Empty(CarouselRules.Automatic(rule, Today, new(2026, 12, 18, utcHour, 0, 0, TimeSpan.Zero), Toronto,
            _ => null));

    [Fact]
    public void TiesPutTheEarlierStartThenTheLowerIdFirst()
    {
        RankedOuting[] tied = [Outing("B", 13, minutes: 5), Outing("C", 12, minutes: 5), Outing("A", 13, minutes: 5)];
        var expected = tied.OrderBy(x => x.Event.Start).ThenBy(x => TodayPlan.EventIdOf(x.Event), StringComparer.Ordinal);
        Assert.Equal(Titles(expected), Titles(CarouselRules.Automatic("closeToHome", tied, Now, Toronto, _ => null)));
    }

    private static Household Family(string faith = "Christian", int children = 2)
    {
        var answers = new Dictionary<string, string[]>
        {
            ["me-interests"] = ["Swimming"], ["faith"] = [faith],
            ["partner-name"] = ["<Luca>"], ["partner-interests"] = ["Cooking"]
        };
        string[] names = ["Leo", "Ada", "Max"];
        for (var i = 0; i < children; i++)
        {
            answers[$"child{i + 1}-name"] = [names[i]];
            answers[$"child{i + 1}-age"] = [(8 - 3 * i).ToString()];
        }
        if (children > 0) answers["child1-interests"] = ["Swimming", "LEGO", "Dinosaurs"];
        return new(answers, new(43.65, -79.38, "America/Toronto"));
    }

    private static RankedOuting[] Events(string interest, int count, double score) =>
        [.. Enumerable.Range(0, count).Select(i => Outing(interest + " " + i, 12, score: score, interests: interest))];

    private static FilledCarousel[] Expand(string signal, string title, Household family, string note = "",
        RankedOuting[]? events = null) => PersonalCarousels.Expand(signal, title, note, family,
        events ?? [.. Events("Swimming", 6, 40), .. Events("LEGO", 5, 90), .. Events("Dinosaurs", 4, 60),
            .. Events("Cooking", 3, 20)], new FaithPreference(["dinosaurs"]));

    [Fact]
    public void ThreePeoplesInterestsComeBeforeAnyonesSecond()
    {
        var rows = Expand("personInterest", "Because {name} loves {interest}", Family());
        Assert.Equal(["Because you love swimming", "Because Leo loves swimming", "Because <Luca> loves cooking"],
            rows.Select(x => x.Title));
        Assert.Equal([1, 2, 3], rows.Select(x => x.Position!.Value));
        Assert.All(rows[0].Events, x => Assert.Contains("Swimming", x.Event.Interests));
    }

    [Fact]
    public void ChildrenFaithAndGoodFitsFollowTheAnswers()
    {
        var row = Assert.Single(Expand("childrenTogether", "For {children} together", Family(children: 3),
            "Ages {ages}"));
        Assert.Equal(("For Leo, Ada and Max together", "Ages 8, 5 and 2"), (row.Title, row.Note));
        Assert.Empty(Expand("childrenTogether", "For {children} together", Family(children: 1)));

        row = Assert.Single(Expand("faith", "Because you’re {faith}", Family()));
        Assert.Equal("Because you’re Christian", row.Title);
        Assert.All(row.Events, x => Assert.StartsWith("Dinosaurs", x.Event.Title));
        foreach (var none in new[] { "No faith", "Something else" })
            Assert.Empty(Expand("faith", "Because you’re {faith}", Family(none)));

        row = Assert.Single(Expand("goodFits", "Good fits {saved}", Family()));
        Assert.Equal("Good fits {saved}", row.Title);
        Assert.StartsWith("LEGO", row.Events[0].Event.Title);
        Assert.Empty(Expand("goodFits", "Good fits", Family(), events: Events("LEGO", 2, 1)));
    }
}
