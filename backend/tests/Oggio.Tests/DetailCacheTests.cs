// Acceptance Test
// Traces to: L2-051, L2-058, L2-370
// Description: Verify detail expiry, empty-read pauses and the 48-hour recheck rule.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Tests;

public class DetailCacheTests
{
    private static readonly DateTimeOffset Now = new(2031, 2, 2, 16, 0, 0, TimeSpan.Zero);
    private static readonly Source Board = LinkIndexTests.Site;
    private sealed record Card(Uri Page, string Published) : EventLink(Page, null, true)
    {
        public override bool PublishesSchedule() => true;
    }

    private sealed class Publisher : ILinkIndex, IFetcher, IEventAdapter
    {
        public string Format => Board.Format;
        public Card[] Links = [new(new(Board.Url, "/events/one"), "First edition")];
        public EventLink? Menu;
        public DateTimeOffset Start = Now.AddHours(30);
        public string? Tag = "\"edition\"";
        public DateTimeOffset? Modified = Now.AddDays(-1);
        public bool Unavailable;
        public readonly List<Uri> Visits = [];
        public readonly HashSet<Uri> NoMatches = [];
        public readonly HashSet<Uri> Failures = [];
        public readonly List<FeedSnapshot?> Previous = [];
        public int Parses;

        public EventLink[] Details(Source source, string html, Uri? origin = null) =>
            Menu == null ? Links : [.. Links, Menu];
        public Uri? Article(SourceGuide guide, string html) => null;
        public Uri? Category(Source source, string html, DateOnly first) => null;
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            if (source.Url == Board.Url)
            {
                Assert.Null(previous);
                return Task.FromResult<Download?>(new("Index", "\"root\""));
            }
            Previous.Add(previous);
            Visits.Add(source.Url);
            return Task.FromResult<Download?>(Unavailable || Failures.Contains(source.Url) ? null :
                previous == null ? new("Detail", Tag, Modified) : new(null));
        }

        public IEnumerable<Listing> Parse(Source source, string content)
        {
            Parses++;
            if (NoMatches.Contains(source.Url)) return [];
            return [new("Session " + source.Url.Segments[^1], Start, Start.AddHours(1), "Hall",
                43.6, -79.6, source.Url.AbsoluteUri, null, 0, 120, [], null) { Tags = ["Science"] }];
        }
    }

    private readonly Publisher pages = new();

    [Fact]
    public void IdentifiersAndScheduleSelectorsAreDifferentPages()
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
        // A page checked 48 hours ago is still evidence (L2-370). The job fetches it again.
        Assert.Equal(2, Verification.Merge([copy], Now).Length);
        Assert.False(copy.Details!.Fresh(first, Now));
        copy.Details.Attempts.Remove(checks.Key(first));
        Assert.Equal("Two", Assert.Single(Verification.Merge([copy], Now)).Title);

        var schedule = new DetailChecks([], 0, 0);
        Assert.True(schedule.SamePage(first, second.AbsoluteUri));
        schedule.Attempts[schedule.Key(first)] = Now;
        Assert.Equal(2, Verification.Merge([feed with { Details = schedule }], Now).Length);
    }

    [Fact]
    public void ADateOrMenuTitleAloneDoesNotEstablishASchedule()
    {
        var link = new EventLink(new(Board.Url, "/events/dinner"), new(2032, 2, 29), false);
        Assert.False(link.PublishesSchedule());
        Assert.False((link with { MenuTitle = "Family Dinner" }).PublishesSchedule());
        Assert.True((link with { Slot = new("Family Dinner", Now.AddDays(6)) }).PublishesSchedule());
    }

    private readonly FakeFeed store = new();
    private readonly Clock clock = new(Now);
    private Task<string> Run(Source? changed = null) => new RefreshHandler(store, pages, [pages],
        Infrastructure.LocalData.Load(), clock, pages).Handle(new(changed ?? Board), default);

    private static readonly Source Seasonal = Board with { EventMenu = new(Board.Url, "/events/") };
    private static readonly Uri MenuPage = new(Board.Url, "/events/summer");

    [Fact]
    public async Task TwoCleanEmptyReadsCanPauseADistantAppointmentButNeverTheNextFortyEightHours()
    {
        var start = Now.AddHours(54);
        pages.Menu = new(MenuPage, DateOnly.FromDateTime(start.UtcDateTime), false)
            { Slot = new("Session summer", start) };
        pages.NoMatches.Add(MenuPage);
        await Run();
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        var twice = store.Latest!.Details!;
        Assert.Equal(2, twice.Validators![MenuPage.AbsolutePath].EmptyReads);
        Assert.Equal(2, pages.Visits.Count(uri => uri == MenuPage));

        clock.Advance(TimeSpan.FromHours(2));
        pages.NoMatches.Clear();
        await Run();
        var held = store.Latest.Details!;
        Assert.Equal(1, held.SkippedEmpty);
        Assert.Equal(0, held.Deferred);
        Assert.Equal(0, held.Reused);
        Assert.Equal(Now.AddHours(2), held.Attempts[MenuPage.AbsolutePath]);
        Assert.Equal(2, pages.Visits.Count(uri => uri == MenuPage));

        clock.Advance(TimeSpan.FromHours(2));
        pages.Start = start;
        await Run();
        Assert.Equal(3, pages.Visits.Count(uri => uri == MenuPage));
        Assert.Equal(0, store.Latest.Details!.SkippedEmpty);
        Assert.All(pages.Visits.Zip(pages.Previous).Where(pair => pair.First == MenuPage), pair => Assert.Null(pair.Second));
        Assert.Null(store.Latest.Listings.Single(x => x.Url == MenuPage.AbsoluteUri).VerifiedAt);
    }

    [Theory]
    [InlineData("failure")]
    [InlineData("changed")]
    [InlineData("conflict")]
    [InlineData("near")]
    [InlineData("series")]
    public async Task FailedOrUncertainDatesDoNotQualifyForAnEmptyPause(string reason)
    {
        var start = Now.AddHours(reason == "near" ? 46 : 100);
        pages.Menu = new(MenuPage, DateOnly.FromDateTime(start.UtcDateTime), reason == "series")
            { Slot = new("Session summer", start) };
        if (reason != "conflict") pages.NoMatches.Add(MenuPage);
        await Run();
        if (reason == "failure") pages.Failures.Add(MenuPage);
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        if (reason == "changed") pages.Menu = pages.Menu with { Slot = new("Revised", start) };
        pages.Failures.Clear();
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        Assert.Equal(0, store.Latest!.Details!.SkippedEmpty);
        Assert.Equal(3, pages.Visits.Count(uri => uri == MenuPage));
        Assert.All(pages.Visits.Zip(pages.Previous).Where(pair => pair.First == MenuPage), pair => Assert.Null(pair.Second));
    }

    [Fact]
    public async Task RepeatedlyEmptySeasonalMenusGetAShortPauseWithoutVerifyingOrPostponingCurrentEvents()
    {
        pages.Menu = new(MenuPage, null, false) { MenuTitle = "Session summer" };
        pages.NoMatches.Add(MenuPage);
        await Run(Seasonal);
        for (var round = 1; round <= 4; ++round)
        {
            store.Latest = JsonSerializer.Deserialize<FeedSnapshot>(JsonSerializer.Serialize(store.Latest));
            clock.Advance(TimeSpan.FromHours(2));
            if (round == 4) pages.NoMatches.Clear();
            await Run(Seasonal);
            var latest = store.Latest!;
            var report = latest.Details!;
            Assert.Equal(0, report.Failed);
            Assert.Equal(0, report.Deferred);
            Assert.Equal(0, report.Reused);
            Assert.Equal(round is 2 or 3 ? 1 : 0, report.SkippedEmpty);
            Assert.Equal(round + 1, pages.Visits.Count(uri => uri != MenuPage));
            Assert.Equal(clock.GetUtcNow(), latest.Listings.Single(e => e.Url != MenuPage.AbsoluteUri).VerifiedAt);
            if (round < 4)
            {
                Assert.Equal(2, pages.Visits.Count(uri => uri == MenuPage));
                Assert.Equal(Now.AddHours(2), report.Attempts[MenuPage.AbsolutePath]);
                Assert.Single(latest.Listings);
            }
            else
            {
                Assert.Equal(3, pages.Visits.Count(uri => uri == MenuPage));
                Assert.Null(pages.Previous.Last());
                Assert.Null(latest.Listings.Single(e => e.Url == MenuPage.AbsoluteUri).VerifiedAt);
            }
        }
    }

    [Theory]
    [InlineData("failure")]
    [InlineData("edited")]
    [InlineData("mapping")]
    [InlineData("dated")]
    [InlineData("named series")]
    [InlineData("changed after pause")]
    [InlineData("ordinary")]
    public async Task DoesNotPauseFailedChangedDatedOrOrdinaryEmptyDetails(string reason)
    {
        var source = reason == "ordinary" ? Board : Seasonal;
        pages.Menu = new(MenuPage, reason == "dated" ? new(2031, 2, 3) : null, reason == "named series")
            { MenuTitle = "Session summer" };
        pages.NoMatches.Add(MenuPage);
        await Run(source);
        clock.Advance(TimeSpan.FromHours(2));
        if (reason == "failure") pages.Failures.Add(MenuPage);
        await Run(source);
        pages.Failures.Clear();
        pages.NoMatches.Clear();
        if (reason == "changed after pause")
        {
            clock.Advance(TimeSpan.FromHours(2));
            await Run(source);
            Assert.Equal(1, store.Latest!.Details!.SkippedEmpty);
        }
        if (reason is "edited" or "changed after pause") pages.Menu = pages.Menu with { MenuTitle = "SESSION SUMMER" };
        if (reason == "mapping") source = source with { Terms = "https://events.example/revised" };
        clock.Advance(TimeSpan.FromHours(2));
        await Run(source);
        Assert.Equal(3, pages.Visits.Count(uri => uri == MenuPage));
        Assert.Null(store.Latest!.Listings.Single(e => e.Url == MenuPage.AbsoluteUri).VerifiedAt);
    }

    [Fact]
    public async Task ExpiredFestivalInASeasonalDirectoryDoesNotCountAsACurrentDate()
    {
        var source = Board with { DetailSuffixes = ["summer"] };
        pages.Links = [];
        pages.Menu = new(MenuPage, null, false);
        pages.Start = Now.AddDays(-21);
        await Run(source);
        clock.Advance(TimeSpan.FromHours(2));
        await Run(source);
        clock.Advance(TimeSpan.FromHours(2));
        await Run(source);
        Assert.Equal(2, pages.Visits.Count);
        var latest = store.Latest!;
        Assert.Empty(latest.Listings);
        Assert.Equal(1, latest.Details!.SkippedEmpty);
        var saved = Assert.Single(latest.Details.Validators!).Value;
        Assert.Null(saved.Tag);
        Assert.Null(saved.Modified);
        Assert.Equal(2, saved.EmptyReads);
        pages.Start = Now.AddDays(4);
        clock.Advance(TimeSpan.FromHours(4));
        await Run(source);
        Assert.Equal(3, pages.Visits.Count);
        Assert.Null(Assert.Single(store.Latest!.Listings).VerifiedAt);
        Assert.Equal(0, Assert.Single(store.Latest.Details!.Validators!).Value.EmptyReads);
    }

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
        await Run(change == "policy" ? Board with { Terms = "https://events.example/new" } : null);
        Assert.Equal(2, pages.Parses);
        Assert.All(pages.Previous, Assert.Null);
        if (change == "policy") Assert.Null(Assert.Single(store.Latest!.Listings).VerifiedAt);
    }

    [Fact]
    public async Task EmptyOrFailedProgrammesDoNotStrandNewOnesOrGainValidators()
    {
        var links = pages.Links = Enumerable.Range(0, 21).Select(n =>
            new Card(new(Board.Url, $"/events/id-{n}"), "First edition")).ToArray();
        pages.Failures.Add(links[0].Page);
        pages.NoMatches.UnionWith(links.Skip(1).Take(19).Select(x => x.Page));
        await Run();
        Assert.Equal(1, store.Latest!.Details!.Failed);
        Assert.Empty(store.Latest.Listings);
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        Assert.Equal(links.Take(16).Select(l => l.Page), pages.Visits);
        Assert.Equal(16, store.Latest!.Details!.Attempts.Count);
        Assert.All(store.Latest.Details.Validators!.Values, page =>
        {
            Assert.Null(page.Tag);
            Assert.Null(page.Modified);
        });
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        Assert.Equal(24, pages.Visits.Count);
        Assert.Equal(links.Select(l => l.Page), pages.Visits.Take(21));
        Assert.Equal(links.Last().Page.AbsoluteUri, Assert.Single(store.Latest!.Listings).Url);
        Assert.All(pages.Previous, Assert.Null);
    }

    [Fact]
    public async Task NegativeResultsExpireAndDoNotCrowdOutPublishedPerformances()
    {
        pages.Links = Enumerable.Range(0, 40).Select(n =>
            new Card(new(Board.Url, $"/events/detail-{n}"), "First")).ToArray();
        var empty = pages.Links[0].Page;
        var current = pages.Links[1].Page;
        pages.NoMatches.Add(empty);
        await Run();
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        Assert.Equal(current, pages.Visits[8]);
        Assert.NotNull(pages.Previous[8]);
        pages.NoMatches.Clear();
        clock.Advance(TimeSpan.FromHours(10));
        await Run();
        Assert.Equal(empty, pages.Visits[16]);
        Assert.Null(pages.Previous[16]);
        Assert.Contains(store.Latest!.Listings, item => item.Url == empty.AbsoluteUri);
    }

    [Fact]
    public async Task UpdatedCardGetsPriorityEvenIfTheLastVisitYieldedNothing()
    {
        pages.Links = Enumerable.Range(0, 18).Select(n =>
            new Card(new(Board.Url, $"/events/id-{n}"), "Original")).ToArray();
        pages.NoMatches.UnionWith(pages.Links.Select(x => x.Page));
        await Run();
        var changed = pages.Links[2] = pages.Links[2] with { Published = "Now available" };
        pages.NoMatches.Remove(changed.Page);
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        Assert.Equal(changed.Page, pages.Visits[8]);
        Assert.Equal(changed.Page.AbsoluteUri, Assert.Single(store.Latest!.Listings).Url);
        Assert.Null(pages.Previous[8]);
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

    [Fact]
    public async Task UsesTheFullBudgetForUnseenProgrammesWhenTheKnownOnesAreDistant()
    {
        pages.Start = Now.AddDays(6);
        pages.Links = Enumerable.Range(0, 19).Select(n =>
            new Card(new(Board.Url, $"/events/future-{n}"), "First")).ToArray();
        await Run();
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        var second = store.Latest!;
        Assert.Equal(16, pages.Visits.Distinct().Count());
        Assert.Equal(8, second.Details!.Reused);
        Assert.Equal(3, second.Details.Deferred);
        Assert.Equal(8, second.Details.Attempts.Values.Count(at => at == Now));
        Assert.All(second.Listings, item => Assert.Null(item.VerifiedAt));
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        Assert.Equal(19, pages.Visits.Count);
        Assert.Equal(19, store.Latest!.Listings.Length);
        Assert.Equal(16, store.Latest.Details!.Reused);
        Assert.Equal(0, store.Latest.Details.Deferred);
        Assert.All(store.Latest.Listings, item => Assert.Null(item.VerifiedAt));
    }

    [Fact]
    public async Task DoesNotMakeDistantDetailsLookNewAndRevisitsThemAfterSixHours()
    {
        pages.Start = Now.AddDays(5);
        await Run();
        var far = pages.Links.Single();
        // A newly discovered session elsewhere keeps this source due.
        var next = new Card(new(Board.Url, "/events/next"), "Tomorrow");
        pages.Links = [far, next];
        pages.Start = Now.AddHours(25);
        store.Latest = store.Latest! with { Details = store.Latest.Details! with { Deferred = 1 } };
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        Assert.Equal([far.Page, next.Page], pages.Visits);
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        var saved = store.Latest!;
        Assert.Equal(1, saved.Details!.Reused);
        Assert.Equal(0, saved.Details.Deferred);
        Assert.Equal(Now, saved.Details.Attempts[far.Page.AbsolutePath]);
        Assert.Null(saved.Listings.Single(x => x.Url == far.Page.AbsoluteUri).VerifiedAt);
        Assert.Equal(clock.GetUtcNow(), saved.Listings.Single(x => x.Url == next.Page.AbsoluteUri).VerifiedAt);
        clock.Advance(TimeSpan.FromHours(2));
        await Run();
        Assert.Equal(2, pages.Visits.Count(url => url == far.Page));
        Assert.Equal(3, pages.Visits.Count(url => url == next.Page));
        Assert.Equal(0, store.Latest!.Details!.Reused);
        Assert.Equal(clock.GetUtcNow(), store.Latest.Details.Attempts[far.Page.AbsolutePath]);
    }

    [Theory]
    [InlineData("approaching")]
    [InlineData("change")]
    [InlineData("mapping")]
    [InlineData("no digest")]
    public async Task RechecksUrgentDistantOrUncorroboratedPages(string reason)
    {
        pages.Start = Now.AddHours(reason == "approaching" ? 50 : 120);
        await Run();
        var saved = store.Latest!;
        var checks = saved.Details! with { Deferred = 1 };
        if (reason == "no digest") checks = checks with { Validators = null };
        store.Latest = saved with { Details = checks };
        if (reason == "change") pages.Links[0] = pages.Links[0] with { Published = "Revised" };
        clock.Advance(TimeSpan.FromHours(2));
        await Run(reason == "mapping" ? Board with { Terms = "https://events.example.org/new" } : Board);
        Assert.Equal(2, pages.Visits.Count);
        Assert.Equal(0, store.Latest!.Details!.Reused);
    }
}
