// Acceptance Test
// Traces to: L2-141, L2-144
// Description: Remember when a later read first found an occurrence, for "New on Oggio".
using Oggio.Domain;

namespace Oggio.Tests;

public class FirstSeenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
    private static Listing Event(string title, string url = "https://example.org/a") => new(title, Now.AddDays(3),
        Now.AddDays(3).AddHours(1), "Pool", 43.65, -79.38, url, 0, 0, 120, [], null);
    private static FeedSnapshot Snapshot(DateTimeOffset at, Listing[] listings) =>
        new("https://example.org/feed", at, null, null, listings);
    private static Listing[] Read(FeedSnapshot? prior, DateTimeOffset at, params Listing[] found) =>
        Verification.Check(prior, found, at, new Catalog([], new()));

    [Fact]
    public void OnlyAnOccurrenceMissingFromTheLastReadIsNew()
    {
        var first = Read(null, Now, Event("Swim"));
        Assert.Null(first[0].FirstSeen);
        var second = Read(Snapshot(Now, first), Now.AddHours(1), Event("Swim"), Event("Skate"));
        Assert.Equal([null, Now.AddHours(1)], second.Select(x => x.FirstSeen));
        var third = Read(Snapshot(Now.AddHours(1), second), Now.AddHours(2), Event("Swim"), Event("Skate"));
        Assert.Equal([null, Now.AddHours(1)], third.Select(x => x.FirstSeen));
    }

    [Fact]
    public void ASecondPublisherDoesNotMakeAKnownEventNewAgain()
    {
        var known = Event("Swim") with { VerifiedAt = null };
        var copied = Event("Swim", "https://other.example/b") with { FirstSeen = Now };
        var merged = Verification.Merge([Snapshot(Now, [known]), Snapshot(Now, [copied])], Now);
        Assert.Null(Assert.Single(merged).FirstSeen);
    }
}
