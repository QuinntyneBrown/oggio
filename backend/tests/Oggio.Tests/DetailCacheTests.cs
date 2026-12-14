using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Tests;

public class DetailCacheTests
{
    private static readonly DateTimeOffset Now = new(2031, 2, 2, 16, 0, 0, TimeSpan.Zero);
    private static readonly Source Board = CalendarIndexTests.Calendar;
    private sealed record Card(Uri Page, string Published) : CalendarLink(Page, null, true);

    private sealed class Publisher : ICalendarIndex, IFetcher, IEventAdapter
    {
        public string Format => Board.Format;
        public Card[] Links = [new(new(Board.Url, "/events/one"), "First edition")];
        public DateTimeOffset Start = Now.AddHours(30);
        public string? Tag = "\"edition\"";
        public DateTimeOffset? Modified = Now.AddDays(-1);
        public bool Unavailable;
        public readonly List<FeedSnapshot?> Previous = [];
        public int Parses;

        public CalendarLink[] Details(Source source, string html, Uri? origin = null) => Links;
        public Uri? Article(CalendarGuide guide, string html) => null;
        public Uri? Category(Source source, string html, DateOnly first) => null;
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            if (source.Url == Board.Url)
            {
                Assert.Null(previous);
                return Task.FromResult<Download?>(new("Index", "\"root\""));
            }
            Previous.Add(previous);
            return Task.FromResult<Download?>(Unavailable ? null :
                previous == null ? new("Detail", Tag, Modified) : new(null));
        }

        public IEnumerable<Listing> Parse(Source source, string content)
        {
            Parses++;
            return [new("Session " + source.Url.Segments[^1], Start, Start.AddHours(1), "Hall",
                43.6, -79.6, source.Url.AbsoluteUri, null, 0, 120, [], null) { Tags = ["Science"] }];
        }
    }

    private readonly Publisher pages = new();

    [Fact]
    public void IdentifiersAndScheduleSelectorsHaveDifferentExpirySemantics()
    {
        var first = new Uri(Board.Url, "/register?event=one");
        var second = new Uri(Board.Url, "/register?event=two");
        var checks = new DetailChecks([], 0, 0) { IncludeQuery = true };
        Assert.False(checks.SamePage(first, second.AbsoluteUri));
        Assert.False(checks.SamePage(first, "https://another.example/register?event=one"));
        checks.Attempts[checks.Key(first)] = Now.AddHours(-48);
        checks.Attempts[checks.Key(second)] = Now;
        Assert.Equal(2, checks.Attempts.Count);
        var a = new Listing("One", Now.AddDays(1), Now.AddDays(1).AddHours(1), "Hall",
            43.6, -79.6, first.AbsoluteUri, null, 0, 120, [], null);
        var b = a with { Title = "Two", Url = second.AbsoluteUri };
        var feed = new FeedSnapshot(Board.Url.AbsoluteUri, Now, null, null, [a, b]) { Details = checks };
        var copy = JsonSerializer.Deserialize<FeedSnapshot>(JsonSerializer.Serialize(feed))!;
        Assert.Equal("Two", Assert.Single(Verification.Merge([copy], Now)).Title);

        var schedule = new DetailChecks([], 0, 0);
        Assert.True(schedule.SamePage(first, second.AbsoluteUri));
        schedule.Attempts[schedule.Key(first)] = Now;
        Assert.Equal(2, Verification.Merge([feed with { Details = schedule }], Now).Length);
    }

    private readonly FakeFeed store = new();
    private readonly Clock clock = new(Now);
    private Task<string> Run(Source? changed = null) => new RefreshHandler(store, pages, [pages],
        Infrastructure.LocalData.Load(), clock, pages).Handle(new(changed ?? Board), default);

    [Fact]
    public async Task UsesOnlyDetailHeadersAndPreservesEvidenceAfterRoundTripAndRecheck()
    {
        await Run();
        var saved = JsonSerializer.Serialize(store.Latest);
        Assert.DoesNotContain("First edition", saved);
        store.Latest = JsonSerializer.Deserialize<FeedSnapshot>(saved);
        var item = Assert.Single(store.Latest!.Listings);
        Assert.Null(item.VerifiedAt);
        Assert.Contains("Science", item.Interests);
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        var cached = pages.Previous.Last()!;
        Assert.Equal(item.Url, cached.Source);
        Assert.Equal(pages.Tag, cached.Tag);
        Assert.Equal(pages.Modified, cached.Modified);
        Assert.Equal(1, pages.Parses);
        var refreshed = Assert.Single(store.Latest!.Listings);
        Assert.Equal(clock.GetUtcNow(), refreshed.VerifiedAt);
        Assert.Equal(item.Interests, refreshed.Interests);
        clock.Advance(TimeSpan.FromHours(2));
        pages.Unavailable = true;
        await Assert.ThrowsAsync<InvalidDataException>(() => Run());
        Assert.Equal(Now.AddHours(2), store.Latest.CheckedAt);
    }

    [Theory]
    [InlineData("index")]
    [InlineData("query")]
    [InlineData("policy")]
    [InlineData("expiry")]
    [InlineData("no headers")]
    [InlineData("bad headers")]
    public async Task RequiresIdenticalInputsAndFreshEvidence(string change)
    {
        if (change is "bad headers" or "no headers")
        {
            pages.Tag = change == "bad headers" ? "*" : null;
            pages.Modified = change == "bad headers" ? Now.AddDays(8) : null;
        }
        if (change == "expiry") pages.Start = Now.AddDays(4);
        await Run();
        var url = pages.Links.Single().Page;
        if (change == "index") pages.Links = [new(url, "Another edition")];
        if (change == "query") pages.Links = [new(new Uri(url, "?other=1"), "First edition")];
        clock.Advance(TimeSpan.FromHours(change == "expiry" ? 48 : change == "policy" ? 1 : 2));
        await Run(change == "policy" ? Board with { Terms = "https://calendar.example/new" } : null);
        Assert.Equal(2, pages.Parses);
        Assert.All(pages.Previous, Assert.Null);
        if (change == "policy") Assert.Null(Assert.Single(store.Latest!.Listings).VerifiedAt);
    }

    [Fact]
    public async Task DeferredDetailsKeepTheirOriginalAgeAndDropChangedCards()
    {
        pages.Links = Enumerable.Range(0, 12).Select(n =>
            new Card(new(Board.Url, $"/events/id-{n}"), "Current")).ToArray();
        await Run();
        var current = pages.Links[4];
        var edited = pages.Links[5];
        pages.Links[5] = edited with { Published = "Updated" };
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        var report = store.Latest!.Details!;
        Assert.False(report.Attempts.ContainsKey(edited.Page.AbsolutePath));
        Assert.Equal(Now, report.Attempts[current.Page.AbsolutePath]);
        Assert.Contains(current.Page.AbsolutePath, report.Validators!.Keys);
        Assert.DoesNotContain(store.Latest.Listings, item => item.Url == edited.Page.AbsoluteUri);
        Assert.Equal(4, store.Latest.Listings.Count(item => item.VerifiedAt != null));
        Assert.Equal(12, pages.Parses);
    }
}
