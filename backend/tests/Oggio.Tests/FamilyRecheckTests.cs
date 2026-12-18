// Acceptance Test
// Traces to: L2-051, L2-390
// Description: Verify group selection, independent shortlists and competing restrictions during a family recheck.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class FamilyRecheckTests
{
    private static readonly DateTimeOffset Now = new(2032, 7, 3, 12, 0, 0, TimeSpan.Zero);
    private static readonly Catalog Data = LocalData.Load();
    private static Source Board(string name) =>
        new("Area", "fake", new($"https://example.org/board/{name}"), "America/Toronto", true, "https://example.org/terms", []);
    private static Listing Slot(string name, int hour) => new(name, Now.AddHours(hour), Now.AddHours(hour + 1),
        "Hall", 43, -79, $"https://example.org/visit/{hour}", 0, 0, 17, ["Books"], Now);

    private static FamilyResult[] Search(Listing[] items) => FamilySearch.Find([
        new("private-family-id", new(43, -79, "America/Toronto"), 1, [7], false, 25,
            Enum.GetValues<DayOfWeek>(), TimeOnly.MinValue, TimeOnly.MaxValue, AdmissionPreference.Any, ["Books"])
    ], items, new StraightLine(Data), Now, Data);

    private sealed class Store : IFeedStore
    {
        private readonly Dictionary<string, FeedSnapshot> feeds = [];
        public void Add(Source source, params Listing[] rows) => feeds.Add(source.Url.AbsoluteUri,
            new(source.Url.AbsoluteUri, Now, "private-etag", null, rows));
        public Task<FeedSnapshot?> Find(string url, CancellationToken token) => Task.FromResult(feeds.GetValueOrDefault(url));
        public Task Put(FeedSnapshot snapshot, CancellationToken token) => throw new NotSupportedException();
    }

    [Fact]
    public void GroupSelectionValidatesEveryApprovedIdAndKeepsRegistryOrder()
    {
        var a = Board("one");
        var b = Board("two");
        var hidden = Board("disabled") with { Approved = false };
        var sources = new[] { a, b, hidden };
        var one = RefreshEstimate.Id(a);
        var two = RefreshEstimate.Id(b);
        Assert.Equal([a, b], RefreshEstimate.Select(sources, two.ToLowerInvariant() + "," + one)!);
        Assert.Equal([b], RefreshEstimate.Select(sources, two)!);
        foreach (var invalid in new[] { "", one + ",", "," + one, one + "," + one.ToLowerInvariant(),
            one + "," + RefreshEstimate.Id(hidden), one + ",0000000000", one + ", " + two, a.Url.AbsoluteUri })
            Assert.Null(RefreshEstimate.Select(sources, invalid));
        Assert.Null(RefreshEstimate.Select([a, b, b with { Region = "Another" }], one + "," + two));
        Assert.Null(RefreshEstimate.Select([a, b, b with { Region = "Another" }], two + ",0000000000"));
    }

    [Fact]
    public async Task ProducesIndependentFirstShortlistAndAllPlansWithoutSharingPrivateResults()
    {
        var sources = Enumerable.Range(1, 5).Select(i => Board(i.ToString())).ToArray();
        var events = Enumerable.Range(1, 5).Select(i => Slot($"Subject {i}", i + 24)).ToArray();
        var store = new Store();
        foreach (var (source, item) in sources.Zip(events)) store.Add(source, item);
        var result = Search(events);
        var plan = await FamilyRechecks.Read(sources, store, Data, Now, result, Search, default);
        Assert.Equal(5, plan.Sources);
        Assert.Equal(6, plan.RequestLimit);
        Assert.Equal(2, plan.First!.RequestLimit);
        Assert.Equal(4, plan.Shortlist!.RequestLimit);
        Assert.Equal(6, plan.All!.RequestLimit);
        Assert.Equal(1, plan.First.Options);
        Assert.Equal(3, plan.Shortlist.Options);
        Assert.Equal(5, plan.All.Options);
        Assert.Equal(sources[..3], RefreshEstimate.Select(sources, plan.Shortlist.Selector));
        var text = JsonSerializer.Serialize(plan);
        foreach (var secret in new[] { "private", "example.org", "Hall", "Books", "Subject", "2032" })
            Assert.DoesNotContain(secret, text);
    }

    [Fact]
    public async Task KeepsCompetingRestrictionsAndLinkedSourcesEvenWhenTheySupplyNoPicks()
    {
        var feeds = new Store();
        var a = Board("main");
        var b = Board("check");
        var c = Board("notice");
        var d = Board("companion");
        var unused = Board("unrelated");
        var hidden = Board("hidden") with { Approved = false };
        var extra = Slot("Separate notice", 6) with { MinAge = 16 };
        var top = Slot("Workshop", 26) with { Corroboration = new(extra.Url, extra.Title), Sources = 1 };
        var broad = Slot("Other event", 25) with { VerifiedAt = Now.AddMinutes(-1) };
        var limit = broad with { MinAge = 16, VerifiedAt = Now };
        var other = Slot("Older group", 29) with { MinAge = 16 };
        feeds.Add(a, broad, top);
        feeds.Add(b, limit, other);
        feeds.Add(c, other with { Title = "  older  GROUP " });
        feeds.Add(d, extra);
        feeds.Add(unused, Slot("No match", 32) with { MinAge = 16 });
        feeds.Add(hidden, top);
        var selected = Search([top, limit, extra, other]);
        Assert.Single(selected[0].Options);
        Source[] sources = [c, b, a, unused, hidden, d];
        var plans = await FamilyRechecks.Read(sources, feeds, Data, Now, selected, Search, default);
        Assert.Equal([c, b, a, d], RefreshEstimate.Select(sources, plans.First!.Selector)!);
        Assert.Equal(plans.First, plans.All);
        Assert.Equal(5, plans.Sources);
    }

    [Fact]
    public async Task NeverOffersASelectorWhenTheSearchChangedOrHasNoResults()
    {
        var source = Board("activity");
        var item = Slot("Morning", 24);
        var store = new FakeFeed();
        // A source read long ago still lists its events, so it can be rechecked (L2-390).
        foreach (var old in new FeedSnapshot[] {
            new(source.Url.AbsoluteUri, Now.AddDays(-3), null, null, [item]),
            new FeedSnapshot(source.Url.AbsoluteUri, Now, null, null, [item]) { GeneratedAt = Now.AddDays(-3) } })
        {
            store.Latest = old;
            Assert.NotNull((await FamilyRechecks.Read([source], store, Data, Now, Search([item]), Search, default)).First);
        }
        foreach (var snapshot in new FeedSnapshot?[] { null,
            new(source.Url.AbsoluteUri, Now.AddTicks(1), null, null, [item]),
            new(source.Url.AbsoluteUri, Now, null, null, [item with { Price = 5 }]),
            new("https://wrong.example/", Now, null, null, [item]) })
        {
            store.Latest = snapshot;
            var plan = await FamilyRechecks.Read([source], store, Data, Now, Search([item]), Search, default);
            Assert.Null(plan.First);
            Assert.Null(plan.Shortlist);
            Assert.Null(plan.All);
        }
        var empty = await FamilyRechecks.Read([source], store, Data, Now, Search([]), Search, default);
        Assert.Null(empty.All);
        Assert.Equal(0, store.Reads);
    }

    [Fact]
    public async Task ChangedLowerRankDoesNotInvalidateAnUnchangedFirstPick()
    {
        var a = Board("first");
        var b = Board("second");
        var morning = Slot("Reading", 24);
        var evening = Slot("Songs", 31);
        var feeds = new Store();
        feeds.Add(a, morning);
        feeds.Add(b, evening with { Audience = "New admission terms" });
        var plans = await FamilyRechecks.Read([a, b], feeds, Data, Now, Search([morning, evening]), Search, default);
        Assert.Equal(RefreshEstimate.Id(a), plans.First!.Selector);
        Assert.Null(plans.Shortlist);
        Assert.Null(plans.All);
    }
}
