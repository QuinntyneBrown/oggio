// Acceptance Test
// Traces to: L2-015, L2-035, L2-051, L2-057, L2-060
// Description: Tag and verify listings on recheck and count one session across duplicate feeds.
using Oggio.Application.Discovery;
using Oggio.Domain;
namespace Oggio.Tests;

public class DiscoveryTests
{
    private readonly Clock clock = new(new DateTimeOffset(2026, 7, 11, 11, 0, 0, TimeSpan.Zero));
    private readonly Source source = new("test", "fake", new Uri("https://example.org"), "America/Toronto", true, "permitted", []);
    private readonly FakeFeed feed = new();
    private Listing Event => new("Swimming lesson", clock.GetUtcNow().AddHours(8), clock.GetUtcNow().AddHours(9), "Pool", 43, -79, "https://example.org", 0, 0, 99, [], null);
    private async Task Run() => await new RefreshHandler(feed, feed, [feed], new(["Swimming"], []), clock).Handle(new(source), default);

    [Fact]
    public async Task ClassifiesStructuredTypesAndTagsAndInvalidatesOnCatalogChange()
    {
        var schema = source with { Format = "jsonld", Venues = new() { ["Hall"] = new(43, -79) } };
        var catalog = Infrastructure.LocalData.Load();
        var page = new Download("""
            <script type="application/ld+json">
            {"@type":["Event","https://schema.org/MusicEvent"],"name":"Summer Days",
             "keywords":["repainting","fossils, book-club", "unsaved marker"],
             "location":{"name":"Hall"},"startDate":"2026-07-11T19:00","endDate":"2026-07-11T20:00"}
            </script>
            """, "tag");
        Task<string> RefreshWith(Catalog settings) =>
            new RefreshHandler(feed, feed, [new Infrastructure.Discovery.SchemaAdapter()], settings, clock)
                .Handle(new(schema), default);
        feed.Response = page;
        await RefreshWith(catalog);
        var first = Assert.Single(feed.Latest!.Listings);
        Assert.Equal(["Live music", "Dinosaurs", "Books"], first.Interests);
        Assert.Empty(first.Tags);
        clock.Advance(TimeSpan.FromHours(2));
        feed.Response = new(null);
        await RefreshWith(catalog);
        var confirmed = Assert.Single(feed.Latest.Listings);
        Assert.Equal(first.Interests, confirmed.Interests);
        feed.Response = page;
        clock.Advance(TimeSpan.FromMinutes(1));
        await RefreshWith(new(["Reading"], [], new() { ["Reading"] = ["book club"] }));
        var updated = Assert.Single(feed.Latest.Listings);
        Assert.Equal(["Reading"], updated.Interests);
        Assert.Equal(confirmed.VerifiedAt, updated.VerifiedAt);
    }

    [Fact]
    public void DiscoveryUsesTheSetupCatalogAndMatchesKeywordsIgnoringCase()
    {
        var catalog = Infrastructure.LocalData.Load();
        Assert.Equal(["Animals", "Nature walks", "Painting", "Dancing", "Live music", "Swimming", "Dinosaurs",
            "Lego", "Football", "Cooking", "Cycling", "Theatre", "Science", "Books", "Markets", "Films"], catalog.Interests);
        Assert.Contains("storytime", catalog.Keywords!["Books"]);
        Assert.Contains("story time", catalog.Keywords["Books"]);
        Assert.Contains("swim", catalog.Keywords["Swimming"]);
        Assert.Contains("splash", catalog.Keywords["Swimming"]);
        Assert.Contains("Leisure Swim", catalog.Keywords["Swimming"]);
        Assert.Contains("concert", catalog.Keywords["Live music"]);
        Assert.Contains("dance", catalog.Keywords["Dancing"]);
        foreach (var interest in catalog.Interests)
        {
            Assert.NotEmpty(catalog.Keywords[interest]);
            foreach (var keyword in catalog.Keywords[interest])
            {
                var listing = Event with { Title = $"Family {keyword.ToUpperInvariant()} day" };
                var tagged = Assert.Single(Verification.Check(null, [listing], clock.GetUtcNow(), catalog));
                Assert.Contains(interest, tagged.Interests);
            }
        }
    }

    [Fact]
    public async Task RechecksNearEventsAndConfirmsUnchangedIncludes304()
    {
        feed.Events = [Event]; await Run();
        var first = Assert.Single(feed.Latest!.Listings);
        Assert.Null(first.VerifiedAt);
        Assert.Contains("Swimming", first.Interests);
        Assert.Equal("etag", feed.Latest.Tag);
        await Run(); Assert.Equal(1, feed.Reads);
        clock.Advance(TimeSpan.FromHours(3));
        feed.Response = new(null);
        await Run();
        Assert.Equal(clock.GetUtcNow(), Assert.Single(feed.Latest.Listings).VerifiedAt);
        Assert.Equal("etag", feed.Latest.Tag);
        clock.Advance(TimeSpan.FromHours(3));
        feed.Response = new("changed");
        feed.Events = [Event];
        await Run(); Assert.Null(Assert.Single(feed.Latest.Listings).VerifiedAt);
        clock.Advance(TimeSpan.FromHours(3)); feed.Events = []; await Run();
        Assert.Empty(feed.Latest.Listings);
    }
    [Fact]
    public async Task EarlyPolicyRefreshPreservesOnlyExistingConfirmationsOfUnchangedSessions()
    {
        var first = Event;
        var changed = first with { Title = "Skating" };
        feed.Events = [first, changed];
        await Run();
        clock.Advance(TimeSpan.FromHours(2));
        var confirmed = clock.GetUtcNow();
        var recent = first with { Title = "Basketball" };
        feed.Events = [first, changed, recent];
        await Run();
        clock.Advance(TimeSpan.FromMinutes(1));
        feed.Events = [first, changed with { End = first.End.AddMinutes(5) }, recent];
        var handler = new RefreshHandler(feed, feed, [feed], new([], []), clock);
        var remapped = source with { Venues = new() { ["Pool"] = new(43, -79) } };
        await handler.Handle(new(remapped), default);
        Assert.Equal(3, feed.Reads);
        Assert.Collection(feed.Latest!.Listings,
            item => Assert.Equal(confirmed, item.VerifiedAt),
            item => Assert.Null(item.VerifiedAt),
            item => Assert.Null(item.VerifiedAt));
        clock.Advance(TimeSpan.FromHours(2));
        await handler.Handle(new(remapped), default);
        Assert.All(feed.Latest.Listings, item => Assert.Equal(clock.GetUtcNow(), item.VerifiedAt));
    }

    [Fact]
    public async Task DistantEventsCanWait()
    {
        feed.Events = [Event with { Start = Event.Start.AddDays(10), End = Event.End.AddDays(10) }];
        await Run(); clock.Advance(TimeSpan.FromHours(3)); await Run();
        Assert.Equal(1, feed.Reads);
        clock.Advance(TimeSpan.FromDays(1)); await Run();
        Assert.NotNull(Assert.Single(feed.Latest!.Listings).VerifiedAt);
    }
    [Fact]
    public void CombinesIndependentSourcesButNotRepetitions()
    {
        var now = clock.GetUtcNow();
        var a = new FeedSnapshot("https://a.example", now, null, null, [Event, Event]);
        var b = new FeedSnapshot("https://b.example", now, null, null, [Event with { Title = " SWIMMING  lesson ", VerifiedAt = now }]);
        var result = Assert.Single(Verification.Merge([a, b], now));
        Assert.Equal(2, result.Sources);
        Assert.Equal(now, result.VerifiedAt);
    }

    [Fact]
    public async Task ChangingOnlyTheEndRequiresAnotherRecheck()
    {
        var original = Event;
        feed.Events = [original];
        await Run();
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        Assert.Equal(clock.GetUtcNow(), Assert.Single(feed.Latest!.Listings).VerifiedAt);
        clock.Advance(TimeSpan.FromHours(2));
        feed.Events = [original with { End = original.End.AddMinutes(30) }];
        await Run();
        Assert.Null(Assert.Single(feed.Latest.Listings).VerifiedAt);
    }
}
