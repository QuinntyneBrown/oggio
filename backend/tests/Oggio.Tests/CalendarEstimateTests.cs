// Acceptance Test
// Traces to: L2-058
// Description: Verify the offline estimate uses the same due, cache and conditional-request rules as a refresh without advancing the clock.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class CalendarEstimateTests
{
    private static readonly Source Feed = new("Region", "fake", new("https://calendar.example/feed?filter=private"),
        "America/Toronto", true, "https://calendar.example/terms", []);
    private static readonly DateTimeOffset Monday = new(2034, 12, 18, 12, 0, 0, TimeSpan.Zero);
    private readonly Catalog catalog = LocalData.Load();

    [Fact]
    public async Task SingleDocumentGuidesUseOneConditionalRequestAndCannotRevalidateAPagedView()
    {
        var clock = new Clock(Monday);
        var source = Feed with { Format = "local-schema", SinglePage = true };
        var store = new FakeFeed { Response = new("<a href='?page=2'>More</a></html>", "revision") };
        var handler = new RefreshHandler(store, store,
            [new Oggio.Infrastructure.Discovery.LocalSchemaAdapter()], catalog, clock);
        var plan = await CalendarEstimate.Read([source], store, catalog, Monday, default);
        Assert.Equal(1, plan.PageLimit);
        await handler.Handle(new(source), default);
        Assert.Equal(1, store.Reads);
        Assert.Equal("revision", store.Latest!.Tag);
        clock.Advance(TimeSpan.FromHours(2));
        store.Response = new(null);
        await handler.Handle(new(source), default);
        Assert.Equal(clock.GetUtcNow(), store.Latest.CheckedAt);
        var paged = source with { SinglePage = false };
        var other = await CalendarEstimate.Read([paged], store, catalog, clock.GetUtcNow(), default);
        Assert.Equal("changed", Assert.Single(other.Sources).Reason);
        Assert.Equal(CalendarPass.SchemaPageLimit, other.PageLimit);
        await Assert.ThrowsAsync<InvalidDataException>(() => handler.Handle(new(paged), default));
    }

    [Fact]
    public void OnlyInlineLocalSchemasCanOptIntoOneDocumentRevalidation()
    {
        static Registry Read(Source item) => Registry.Read(new MemoryStream(
            JsonSerializer.SerializeToUtf8Bytes(new Registry([item]))));
        var source = Feed with { Format = "local-schema", SinglePage = true };
        Assert.True(Assert.Single(Read(source).Sources).SinglePage);
        Assert.Throws<InvalidDataException>(() => Read(source with { Format = "jsonld" }));
        Assert.Throws<InvalidDataException>(() => Read(source with { DetailPath = "/event/" }));
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("527040", true)]
    [InlineData("527041", false)]
    [InlineData(" 120", false)]
    [InlineData("-30", false)]
    [InlineData("+30", false)]
    [InlineData("2.5", false)]
    [InlineData("1e3", false)]
    public void RequiresBoundedWholeMinutes(string text, bool valid) =>
        Assert.Equal(valid, CalendarEstimate.TryMinutes(text, out _));

    [Fact]
    public async Task ProjectsTheDueBoundaryWithoutAdvancingTheClockOrRefreshingTheCache()
    {
        var clock = new Clock(Monday);
        var store = new FakeFeed();
        await new RefreshHandler(store, store, [store], catalog, clock).Handle(new(Feed), default);
        var snapshot = store.Latest;
        foreach (var (minutes, requests) in new[] { (119, 0), (120, 2), (525600, 2) })
        {
            var when = clock.GetUtcNow().AddMinutes(minutes);
            var result = await CalendarEstimate.Read([Feed], store, catalog, when, default);
            Assert.Equal(when, result.AsOf);
            Assert.Equal(requests, result.RequestLimit);
            Assert.Equal(Monday, clock.GetUtcNow());
            Assert.Same(snapshot, store.Latest);
            Assert.Equal(1, store.Reads);
        }
    }

    [Fact]
    public async Task DiagnosticIdCanNarrowToOneApprovedCalendarButNeverForceADownload()
    {
        var other = Feed with { Url = new("https://calendar.example/feed?filter=other") };
        var sources = new[] { Feed, other };
        var id = CalendarEstimate.Id(Feed);
        Assert.Same(Feed, CalendarEstimate.ById(sources, id.ToLowerInvariant()));
        Assert.Null(CalendarEstimate.ById([other], id));
        Assert.Null(CalendarEstimate.ById([Feed with { Approved = false }], id));
        Assert.Null(CalendarEstimate.ById([Feed, Feed with { Region = "Elsewhere" }], id));
        Assert.Null(CalendarEstimate.ById(sources, id[..8]));
        Assert.Null(CalendarEstimate.ById(sources, Feed.Url.AbsoluteUri));
        var store = new FakeFeed();
        var refresh = new RefreshHandler(store, store, [store], catalog, new Clock(Monday));
        var selected = CalendarEstimate.ById(sources, id)!;
        await refresh.Handle(new(selected), default);
        var estimate = await CalendarEstimate.Read([selected], store, catalog, Monday, default);
        Assert.Equal("cached", Assert.Single(estimate.Sources).Reason);
        Assert.Equal(0, estimate.RequestLimit);
        Assert.Equal("Not due", await refresh.Handle(new(selected), default));
        Assert.Equal(1, store.Reads);
    }

    [Fact]
    public async Task ReusesRefreshDecisionWithoutFetchingOrWriting()
    {
        var store = new FakeFeed();
        var clock = new Clock(Monday);
        var handler = new RefreshHandler(store, store, [store], catalog, clock);
        async Task Check(string reason, int calls)
        {
            var before = store.Latest;
            var reads = store.Reads;
            var result = await CalendarEstimate.Read([Feed], store, catalog, clock.GetUtcNow(), default);
            Assert.Equal(reason, Assert.Single(result.Sources).Reason);
            Assert.Equal(calls, result.RequestLimit);
            Assert.Same(before, store.Latest);
            Assert.Equal(reads, store.Reads);
            await handler.Handle(new(Feed), default);
            Assert.Equal(reads + result.ToRefresh, store.Reads);
        }
        await Check("new", 2);
        await Check("cached", 0);
        clock.Advance(TimeSpan.FromHours(2));
        await Check("due", 2);
        store.Latest = store.Latest! with { Mapping = "prior-version" };
        await Check("changed", 2);
        await Check("cached", 0);
    }

    [Fact]
    public async Task CountsCommonHostsOnceAndOmitsPathsAndDisabledSourcesFromCosts()
    {
        var pages = Feed with { Url = new Uri("https://calendar.example/other"), Format = "shared-events" };
        var disabled = Feed with { Url = new Uri("https://disabled.example/new"), Approved = false };
        var result = await CalendarEstimate.Read([Feed, pages, disabled], null, catalog, Monday, default);
        Assert.Equal(2, result.ToRefresh);
        Assert.Equal(13, result.PageLimit);
        Assert.Equal(14, result.RequestLimit);
        Assert.Equal("disabled", result.Sources.Last().Reason);
        Assert.Equal(0, result.Sources.Last().PageLimit);
        Assert.Equal(3, result.Sources.DistinctBy(s => s.Id).Count());
        Assert.Equal(new PublisherEstimate("calendar.example", 13), Assert.Single(result.Publishers));
        Assert.DoesNotContain("filter", JsonSerializer.Serialize(result));
        Assert.DoesNotContain("private", JsonSerializer.Serialize(result));
    }

    [Fact]
    public async Task CoversTheActualLocalWindowAndOnlyApprovedSupplements()
    {
        var weekly = Feed with
        {
            Format = "local-weekly",
            Weekly = new("Activities", "ON", new("https://centre.example/guide"))
        };
        var month = Feed with
        {
            Format = "local-month", DetailPath = "/events/", Url = new("https://hall.example/events/month/"),
            Series = new(["family"], [])
            {
                Companion = new(new("https://centre.example/events"), "/e/", "https://centre.example/terms", true)
            }
        };
        // Local Monday the 18th covers exactly two calendar weeks and ends
        // at month end. The UTC day changes before the local day changes.
        var first = await CalendarEstimate.Read([weekly, month], null, catalog, Monday.AddHours(16), default);
        Assert.Equal(10, first.PageLimit);
        Assert.Equal(3, first.PolicyLimit);
        Assert.Equal(3, first.Publishers.Single(p => p.Host == "centre.example").PageLimit);
        var next = await CalendarEstimate.Read([weekly, month], null, catalog, Monday.AddHours(17), default);
        Assert.Equal(12, next.PageLimit);
        var limited = month with { Series = month.Series! with { Companion = month.Series.Companion! with { Approved = false } } };
        var denied = await CalendarEstimate.Read([limited], null, catalog, Monday, default);
        Assert.Equal(5, denied.PageLimit);
        Assert.Single(denied.Publishers);
    }

    [Fact]
    public async Task IncludesGuidesAndAgreesAcrossSourceAndPublisherTotals()
    {
        var registry = Registry.Load(includeLocal: true);
        var cold = await CalendarEstimate.Read(registry.Sources, null, catalog, Monday, default);
        Assert.Equal(registry.Sources.Count(s => s.Approved), cold.ToRefresh);
        Assert.Equal(cold.Sources.Sum(c => c.PageLimit), cold.Publishers.Sum(c => c.PageLimit));
        Assert.Equal(cold.Sources.Select(c => c.Id).Distinct().Count(), cold.Sources.Length);
        foreach (var s in registry.Sources.Where(s => s.Approved && s.Notices?.Approved == true))
            Assert.Contains(cold.Publishers, h => h.Host == s.Notices!.Url.IdnHost && h.PageLimit >= 2);
    }
}
