// Acceptance Test
// Traces to: L2-264, L2-282, L2-370
// Description: Imported events reach the catalogue with their own evidence, and a refresh replaces them.
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Tests;

public sealed class OgCatalogueTests : IDisposable
{
    private readonly TransferSite site = new();
    private readonly Clock clock = new(TransferSite.Now);
    private readonly List<IDisposable> open = [];
    public void Dispose()
    {
        foreach (var item in open) item.Dispose();
        site.Dispose();
    }

    private static DateTimeOffset Now => TransferSite.Now;
    private static readonly DateTimeOffset Ten = Now.AddHours(-2);
    private const string Url = "https://one.example.org/events";
    private const string Former = "https://one.example.org/events?v=1";
    private const string Local = "https://library.example.org/programs";

    private static Source Site(string url, string format = "ical", string? formerly = null, string? detail = null) =>
        new("ottawa", format, new(url), "America/Toronto", true, "Terms", [])
            { Formerly = formerly == null ? null : new(formerly), DetailPath = detail };

    private static Listing Walk(decimal price = 0, string title = "Winter walks") => TransferSite.Listing(title, price: price);

    private PublicEventIndex Index(params Source[] sources)
    {
        var index = new PublicEventIndex(clock, new(sources.Length == 0 ? [Site(Url)] : sources));
        open.Add(index);
        return index;
    }

    private async Task<Listing[]> Read(PublicEventIndex index)
    {
        await using var db = site.Db();
        return await new FeedStore(db, index).Read(default);
    }

    private async Task<Listing[]> Upcoming(PublicEventIndex index)
    {
        await using var db = site.Db();
        IListings store = new FeedStore(db, index);
        return [.. (await store.Upcoming(default)).Select(known => known.Item)];
    }

    private static string[] Titles(Listing[] listings) => listings.Select(x => x.Title).Order().ToArray();

    private void Import(DateTimeOffset checkedAt, string source, params Listing[] listings)
    {
        var path = site.Write($"{Guid.NewGuid():N}.json", EventFile.Document(OgPreviewTests.Feed(checkedAt, source, listings)));
        var result = site.Og("events", "import", "--local", "--input", path);
        Assert.Equal((0, true), (result.Exit, result.Out.Contains("Committed")));
    }

    private Task Published(Listing[] listings, DateTimeOffset? checkedAt = null, DetailChecks? details = null) => site.Seed(
        TransferSite.Approved(Url),
        TransferSite.Row(Url, new FeedSnapshot(Url, checkedAt ?? Ten, null, null, listings) { Details = details }));

    // L2-261.5: the operator's own address answers for listings whose publisher has no directory entry.
    [Fact]
    public async Task L2_261_5_OggioListingsImportExportAndReachTheCatalogue()
    {
        await using (var db = site.Db()) await TransferPolicy.Sync(db, new([]), [], default);
        Import(Ten, "https://www.oggio.ca", Walk());

        Assert.Equal(["Winter walks"], Titles(await Read(Index())));
        var path = site.File("again.json");
        Assert.Equal(0, site.Og("events", "export", "--local", "--output", path).Exit);
        Assert.Equal(0, site.Og("events", "validate", "--input", path).Exit);
    }

    [Fact]
    public async Task L2_264_1_EveryWarmCacheShowsAnImportAfterExpiry()
    {
        await Published([Walk() with { VerifiedAt = Ten }]);
        PublicEventIndex first = Index(), second = Index();
        Assert.Equal(0, Assert.Single(await Read(first)).Price);
        Assert.Single(await Read(second));

        // The publisher's check time does not move, so only the revision says that something changed.
        Import(Ten.AddHours(1), Url, Walk(5), Walk(title: "Swim"));
        clock.Advance(TimeSpan.FromMinutes(3));
        foreach (var index in new[] { first, second })
        {
            var listings = await Read(index);
            Assert.Equal(["Swim", "Winter walks"], Titles(listings));
            var walk = listings.Single(x => x.Title == "Winter walks");
            // The import carries no verification, and import time creates none.
            Assert.Equal((5, (DateTimeOffset?)null), (walk.Price!.Value, walk.VerifiedAt));
        }
    }

    [Fact]
    public async Task L2_264_1_AnImportOnlySourceIsShownWhileItsFirstFetchStaysDue()
    {
        await site.Seed(TransferSite.Approved(Url));
        var index = Index();
        Assert.Empty(await Read(index));
        Import(Ten, Url, Walk());
        clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Single(await Read(index));
        await using var db = site.Db();
        Assert.Null(await new FeedStore(db, index).Find(Url, default));
        Assert.Null((await db.Feeds.SingleAsync()).Health);
    }

    [Fact]
    public async Task L2_264_1_AGrantedLocalSourceIsReadableUntilItsGrantIsRevoked()
    {
        await site.Seed(TransferSite.Approved(Local, "local-program", published: true));
        // The production registry leaves local adapters out, so nothing schedules this source.
        var index = Index();
        Import(Ten, Local, Walk(title: "Story time"));
        Assert.Equal(["Story time"], Titles(await Read(index)));

        await using (var db = site.Db())
        {
            var source = await db.TransferSources.SingleAsync();
            source.Published = false;
            await db.SaveChangesAsync();
        }
        clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Empty(await Read(index));
    }

    [Fact]
    public async Task L2_264_2_EachObservationKeepsItsOwnAge()
    {
        await Published([Walk(title: "Fresh"), Walk(title: "Replaced")]);
        Import(Now.AddHours(-47), Url, Walk(title: "Old import"));
        await using (var db = site.Db())
        {
            var row = await db.Feeds.SingleAsync();
            var blocks = JsonSerializer.Deserialize<ImportedBlock[]>(row.Imported!)!;
            row.Imported = JsonSerializer.Serialize(blocks.Append(new(Url, Now.AddHours(-49), null, [Walk(5, "Replaced")])));
            await db.SaveChangesAsync();
        }
        var index = Index();
        // Each stays until it ends, whatever its age (L2-370). The replacement shows once, not beside the copy it replaced.
        Assert.Equal(["Fresh", "Old import", "Replaced"], Titles(await Read(index)));
        clock.Advance(TimeSpan.FromHours(2));
        Assert.Equal(["Fresh", "Old import", "Replaced"], Titles(await Read(index)));
    }

    [Fact]
    public async Task L2_264_2_OldPublisherFactsStayBesideAFreshImport()
    {
        await Published([Walk(title: "Stale")], Now.AddDays(-5));
        Import(Ten, Url, Walk(title: "Swim"));
        Assert.Equal(["Stale", "Swim"], Titles(await Read(Index())));
        Assert.Equal(["Stale", "Swim"], Titles(await Upcoming(Index())));
    }

    [Fact]
    public async Task L2_264_2_LinkedSourcesNeedPageEvidenceOfAnyAge()
    {
        await site.Seed(TransferSite.Approved(Url));
        Import(Ten, Url,
            Walk(title: "Checked") with { DetailCheckedAt = Ten },
            Walk(title: "No evidence"),
            Walk(title: "Old page") with { DetailCheckedAt = Now.AddHours(-49) },
            Walk(title: "Audience ended") with { DetailCheckedAt = Ten, AudienceUntil = Now.AddMinutes(10) });
        var index = Index(Site(Url, detail: "/events/"));
        Assert.Equal(["Audience ended", "Checked", "Old page"], Titles(await Read(index)));
        clock.Advance(TimeSpan.FromMinutes(11));
        Assert.Equal(["Checked", "Old page"], Titles(await Read(index)));
        // A pick needs that evidence. Finding an event does not.
        Assert.Equal(["Audience ended", "Checked", "No evidence", "Old page"], Titles(await Upcoming(index)));
    }

    private async Task Refresh(PublicEventIndex index, FeedSnapshot snapshot, Action? during = null)
    {
        await using var db = site.Db();
        var store = new FeedStore(db, index);
        await store.Find(snapshot.Source, default);
        during?.Invoke();
        await store.Put(snapshot, default);
    }

    [Fact]
    public async Task L2_264_3_ACompleteRefreshReplacesImportsAtBothAddresses()
    {
        await site.Seed(TransferSite.Approved(Url, formerly: Former),
            TransferSite.Row(Former, null, new ImportedBlock(Url, Ten, null, [Walk(title: "Former import")])));
        await using (var db = site.Db())
        {
            db.Feeds.Single().Data = "null";
            await db.SaveChangesAsync();
        }
        var index = Index(Site(Url, formerly: Former));
        Import(Ten, Url, Walk(title: "Swim"));
        Assert.Contains("Swim", Titles(await Read(index)));

        await Refresh(index, new(Url, Now, null, null, [Walk(title: "Published")]));
        clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Equal(["Published"], Titles(await Read(index)));
        await using var after = site.Db();
        Assert.All(await after.Feeds.ToListAsync(), row => Assert.Null(row.Imported));
    }

    [Fact]
    public async Task L2_264_3_AFailedRefreshKeepsImportsAndAPartialOneRetiresOnlyWhatItCovered()
    {
        await Published([]);
        Import(Ten, Url, Walk(title: "Covered"), Walk(title: "Unresolved"));
        var index = Index();
        await using (var db = site.Db())
            await new SourceMonitor(db, clock).Failure(Site(Url), "Publisher unavailable", default);
        Assert.Equal(["Covered", "Unresolved"], Titles(await Read(index)));

        var partial = new DetailChecks([], Failed: 1, Deferred: 0);
        await Refresh(index, new(Url, Now, null, null, [Walk(title: "Covered")]) { Details = partial });
        await using var after = site.Db();
        var kept = JsonSerializer.Deserialize<ImportedBlock[]>((await after.Feeds.SingleAsync()).Imported!)!;
        Assert.Equal(["Unresolved"], kept.SelectMany(b => b.Listings).Select(x => x.Title));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task L2_264_3_AnImportDuringAFetchCancelsTheStaleRefreshWrite(bool existing)
    {
        if (existing) await Published([Walk(title: "Before")]);
        else await site.Seed(TransferSite.Approved(Url));
        var index = Index();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => Refresh(index,
            new(Url, Now, null, null, [Walk(title: "Stale write")]), () => Import(Ten.AddHours(1), Url, Walk(title: "Swim"))));
        Assert.Contains("Swim", Titles(await Read(index)));
        Assert.DoesNotContain("Stale write", Titles(await Read(Index())));

        // The next pass reads the latest state and succeeds.
        await Refresh(index, new(Url, Now, null, null, [Walk(title: "Published")]));
        Assert.Equal(["Published"], Titles(await Read(Index())));
    }
}
