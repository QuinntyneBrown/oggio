// Acceptance Test
// Traces to: L2-044, L2-047, L2-055, L2-057, L2-058
// Description: Verify discovery search results follow the stored listings, polite sources and refresh windows.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class DiscoverySearchTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly Listing Event = new("Garden club", Now.AddHours(4), Now.AddHours(5),
        "Clubhouse", 43.65, -79.38, "https://club.example/1", null, 0, 17, [], Now,
        Category: "Community", Audience: "Ages 0–17", ChildRequired: true);
    private static readonly Household Family = new(new()
    {
        ["child1-age"] = ["8"], ["child1-name"] = ["PrivateName"], ["child1-interests"] = ["Books"],
        ["faith"] = ["PrivateFaith"], ["travel"] = ["30"]
    }, new(43.65, -79.38, "America/Toronto"));

    [Theory]
    [InlineData("2026-03-08T05:00:00Z", 23)]
    [InlineData("2026-11-01T04:00:00Z", 25)]
    public void SharedAndRawFeedsAgreeOverClockChanges(string midnight, int hours)
    {
        var now = DateTimeOffset.Parse(midnight);
        var next = now.AddHours(hours);
        var starts = new[] { now.AddMinutes(-1), now.AddHours(1), next.AddMinutes(-1), next, next.AddDays(1) };
        var raw = starts.SelectMany(at =>
        {
            var session = Event with { Start = at, End = at.AddHours(1), VerifiedAt = now };
            return new[] { session, session with { Venue = "  CLUBHOUSE " } };
        }).ToArray();
        var merged = Verification.Merge([new("https://example.org/meetings", now, null, null, raw)], now);
        var source = Schedule.Build(Family, raw, new FakeListings(), now, 2);
        var shared = Schedule.Build(Family, merged, new FakeListings(), now, 2, merged: true);
        Assert.Equal([2, 1], shared.Select(day => day.CheckedCount));
        Assert.Equal([2, 1], shared.Select(day => day.OptionCount));
        Assert.Equal(JsonSerializer.Serialize(source), JsonSerializer.Serialize(shared));
    }

    [Fact]
    public async Task RequiresAHouseholdAndLimitsTheHorizon()
    {
        await using var app = new FamilyHost();
        using var browser = app.Browser();
        const string path = "/api/discovery?days=";
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(path + "7")).StatusCode);
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync(path + "7")).StatusCode);
        app.Store.Families[Assert.Single(app.Store.Families.Keys)] = Family;
        foreach (var days in new[] { "", "x", "1", "8", "31" })
            Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync(path + days)).StatusCode);
        Assert.Equal(2, (await browser.GetFromJsonAsync<DiscoveryWindow>(path + "30"))!.Events.Length);
        browser.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip, deflate, br");
        using var compressed = await browser.GetAsync(path + "7");
        compressed.EnsureSuccessStatusCode();
        Assert.Contains("gzip", compressed.Content.Headers.ContentEncoding);
        Assert.Contains("Accept-Encoding", compressed.Headers.Vary);
        Assert.True(compressed.Headers.CacheControl?.NoStore);
        using var household = await browser.GetAsync("/api/household");
        Assert.True(household.Headers.CacheControl?.NoStore);
        Assert.Empty(household.Content.Headers.ContentEncoding);
    }

    [Fact]
    public async Task AllSearchResultsMeetTheHardRulesAndOnlyExposeListingFacts()
    {
        var listings = new FakeListings(Event, Event, Event with { Title = "Lost", VerifiedAt = null },
            Event with { Title = "Teens", MinAge = 13 }, Event with { Title = "Distant", Latitude = 46 },
            Event with { Title = "Conflict", Start = Now.AddHours(6), End = Now.AddHours(7) },
            Event with { Title = "Too late to leave", Start = Now.AddMinutes(1) },
            Event with { Title = "Book club", Interests = ["Books"] },
            Event with { Title = "Unknown", UnknownEnd = true, Start = Now.AddDays(1), End = Now.AddDays(1).AddHours(3) },
            Event with { Title = "High price", Price = 100, VerifiedAt = null, Start = Now.AddDays(2), End = Now.AddDays(2).AddHours(1) });
        await using var app = new FamilyHost(listings);
        using var browser = app.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        app.Store.Families[Assert.Single(app.Store.Families.Keys)] = Family with
        {
            Plans = [new(Guid.NewGuid(), "PrivatePlan", "Saturday", "14:00", "15:00")]
        };
        var response = await browser.GetAsync("/api/discovery?days=7");
        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl?.NoStore);
        var json = await response.Content.ReadAsStringAsync();
        foreach (var value in new[] { "PrivateName", "PrivateFaith", "PrivatePlan", "latitude", "longitude", "verifiedAt", "matchName", "matchInterest" })
            Assert.DoesNotContain(value, json, StringComparison.OrdinalIgnoreCase);
        var result = await response.Content.ReadFromJsonAsync<DiscoveryWindow>();
        Assert.Equal(7, result!.Days);
        Assert.Equal(TimeSpan.FromHours(-4), result.AsOf.Offset);
        Assert.Equal(["Book club", "Garden club", "Unknown", "High price"], result.Events.Select(x => x.Title));
        Assert.Null(result.Events[2].End);
        Assert.Null(result.Events[2].Price);
        var week = await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7");
        Assert.Equal(result.Events.Length, week!.Sum(day => day.OptionCount));
        Assert.Empty(week![2].Picks);
    }

    [Fact]
    public void HighlightsDifferentActivitiesWhenThereAreGoodAlternatives()
    {
        var items = Enumerable.Range(0, 7).SelectMany(i =>
        {
            var item = Event with { Start = Event.Start.AddDays(i), End = Event.End.AddDays(i) };
            return new[] { item, item with { Venue = "Second venue" }, item with { Title = "Painting" } };
        }).ToArray();
        var week = Schedule.Build(Family, items, new FakeListings(), Now, 7);
        var month = Schedule.Build(Family, items.Reverse().ToArray(), new FakeListings(), Now, 30);
        Assert.Equal("Garden club", week[0].Picks[0].Title);
        Assert.Equal("Painting", week[1].Picks[0].Title);
        Assert.All(week, day =>
        {
            Assert.Equal(3, day.OptionCount);
            Assert.Equal(2, day.Picks.Select(pick => pick.Title).Distinct().Count());
        });
        Assert.Equal(week.SelectMany(d => d.Picks), month.Take(7).SelectMany(d => d.Picks));
    }

    [Fact]
    public void AWeekCanFeatureSevenDifferentActivitiesWithoutLosingTheStrongestFit()
    {
        var titles = new[] { "Leisure Swim", "Leisure Swim: Preschool", "Birding", "Crafts", "Dance", "Games", "Reading", "Science" };
        var events = Enumerable.Range(0, 7).SelectMany(i => titles.Select(title => Event with
        {
            Title = title, Start = Event.Start.AddDays(i), End = Event.End.AddDays(i),
            Interests = title.StartsWith("Leisure Swim", StringComparison.Ordinal) ? ["Books"] : [],
            Price = title.StartsWith("Leisure Swim", StringComparison.Ordinal) ? 0 : null
        })).ToArray();
        var week = Schedule.Build(Family, events, new FakeListings(), Now, 7);
        Assert.Equal(7, week.Select(day => day.Picks[0].Title).Distinct().Count());
        Assert.All(week, day => Assert.Contains(day.Picks, p => p.Title == "Leisure Swim"));
        Assert.DoesNotContain(week.SelectMany(day => day.Picks), p => p.Title == "Leisure Swim: Preschool");
    }

    [Fact]
    public void FiltersConflictingPreschoolAgeLimitsAndRequiresAChildForFamilyDropIns()
    {
        var source = new Source("Toronto", "toronto-drop-in", new("https://example.org"),
            "America/Toronto", true, "https://example.org/terms", new() { ["12"] = new(43.65, -79.38, "Centre") });
        var rows = new[] { ("Leisure Swim: Preschool", "0", "None"), ("Leisure Swim: Preschool", "0", "5"),
            ("Badminton with Family", "6", "None"), ("Open Gym", "60", "None") }.Select(x => new Dictionary<string, object>
        {
            ["Course Title"] = x.Item1, ["Age Min"] = x.Item2, ["Age Max"] = x.Item3, ["Location ID"] = 12,
            ["First Date"] = "2026-07-11", ["Last Date"] = "2026-07-11", ["DayOftheWeek"] = "Saturday",
            ["Start Hour"] = 10, ["Start Minute"] = 0, ["End Hour"] = 11, ["End Min"] = 0
        }).ToArray();
        var data = JsonSerializer.Serialize(new { success = true, result = new { total = rows.Length, records = rows } });
        var items = new TorontoAdapter().Parse(source, data).ToArray();
        Assert.Equal(2, items.Length);
        Assert.All(items, x => Assert.False(x.FitsAges([])));
        Assert.True(items[0].FitsAges([4]));
        Assert.Equal(0, items[0].Price);
        Assert.Null(items[1].Price);
        Assert.False(items[0].FitsAges([8]));
        Assert.True(items[1].FitsAges([8]));
        Assert.False(items[1].FitsAges([5, 8]));
    }

    [Fact]
    public async Task CacheCoalescesReadsAndKeepsAFeedPastFortyEightHours()
    {
        var clock = new Clock(Now);
        const string url = "https://club.example/";
        var stamp = Now.AddHours(-48).AddSeconds(2);
        using var cache = new PublicEventIndex(clock, new([Site(url)]));
        Task<Dictionary<string, DateTimeOffset?>> Check(CancellationToken token) =>
            Task.FromResult(new Dictionary<string, DateTimeOffset?> { [url] = stamp });
        var reads = 0;
        async Task<FeedSnapshot[]> Load(string[] keys, CancellationToken token)
        {
            Interlocked.Increment(ref reads);
            await Task.Yield();
            return [new(url, stamp, null, null, [Event])];
        }
        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => cache.Read(Check, Load, default)));
        Assert.All(results, result => Assert.Single(result));
        Assert.Equal(1, reads);
        // The feed turns 48 hours old. Its event stays, and nothing is loaded again (L2-390).
        clock.Advance(TimeSpan.FromSeconds(3));
        Assert.Single(await cache.Read(Check, Load, default));
        clock.Advance(TimeSpan.FromDays(3));
        Assert.Single(await cache.Read(Check, Load, default));
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task TheInMemoryIndexKeepsAnOldPublicationWithoutRepeatedDownloads()
    {
        var clock = new Clock(Now);
        const string url = "https://club.example/";
        using var cache = new PublicEventIndex(clock, new([Site(url)]));
        var reads = 0;
        Task<Listing[]> Read() => cache.Read(
            _ => Task.FromResult(new Dictionary<string, DateTimeOffset?> { [url] = Now }),
            (_, _) =>
            {
                reads++;
                return Task.FromResult<FeedSnapshot[]>([new(url, Now, null, null, [Event])
                    { GeneratedAt = Now.AddHours(-48).AddSeconds(1) }]);
            }, default);
        Assert.Single(await Read());
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Single(await Read());
        clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Single(await Read());
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task OnlyTheLocalLauncherChecksBrieflyForMissingSourcesDuringStartup()
    {
        var clock = new Clock(Now);
        const string url = "https://club.example/";
        var registry = new Registry([Site(url)]);
        using var hosted = new PublicEventIndex(clock, registry);
        using var local = new PublicEventIndex(clock, registry, refreshingLocally: true);
        var versions = new Dictionary<string, DateTimeOffset?>();
        Task<Listing[]> Read(PublicEventIndex index) => index.Read(_ => Task.FromResult(versions),
            (_, _) => Task.FromResult<FeedSnapshot[]>([new(url, Now, null, null, [Event])]), default);
        Assert.Empty(await Read(hosted));
        Assert.Empty(await Read(local));
        Assert.False(hosted.AwaitingSources);
        Assert.True(local.AwaitingSources);
        clock.Advance(TimeSpan.FromSeconds(10));
        versions.Add(url, Now);
        Assert.Single(await Read(local));
        Assert.False(local.AwaitingSources);
        using var offline = new PublicEventIndex(clock, registry, refreshingLocally: true);
        versions.Clear();
        Assert.Empty(await Read(offline));
        Assert.True(offline.AwaitingSources);
        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.False(offline.AwaitingSources);
    }

    private static Source Site(string url) =>
        new("Canada", "rss", new Uri(url), "America/Toronto", true, "https://example.org/terms", new());

    [Fact]
    public async Task MigratesStoredFeedsInPlaceAndLoadsOnlyApprovedIntactRevisions()
    {
        using var database = new SqliteConnection("Data Source=:memory:");
        await database.OpenAsync();
        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite(database).Options);
        await db.GetService<IMigrator>().MigrateAsync("20261213190115_Events");
        var legacy = new FeedSnapshot("https://club.example/", Now, null, null, [Event]);
        var invalid = "https://invalid.example/";
        var longUrl = "https://long.example/?id=" + new string('a', 480);
        var data = JsonSerializer.Serialize(legacy);
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Feeds (Id, Data) VALUES ({legacy.Source}, {data})");
        await db.Database.MigrateAsync();
        var clock = new Clock(Now);
        using var index = new PublicEventIndex(clock, new([Site(legacy.Source), Site(longUrl), Site(invalid)]));
        var store = new FeedStore(db, index);
        db.Add(new FeedRow { Id = invalid, Data = "{bad" });
        await store.Put(legacy with { Source = "https://removed.example/", Listings = [Event with { Title = "Removed" }] }, default);
        await store.Put(legacy with { Source = longUrl, Listings = [Event with { Title = "Long" }] }, default);
        db.ChangeTracker.Clear();
        Assert.Null(await store.Find(invalid, default));
        await store.Put(legacy with { Source = invalid, Listings = [null!] }, default);
        Assert.Null(await store.Find(invalid, default));
        await store.Put(legacy with { Source = invalid, Listings = [Event with { Url = "https://localhost/app" }] }, default);
        Assert.Null(await store.Find(invalid, default));
        foreach (var broken in new[]
        {
            Event with { Corroboration = new("file:///events", "A listing") },
            Event with { Corroboration = new("https://events.example/event", "") },
            Event with { TicketQuote = new(10, 1, null) }
        })
        {
            await store.Put(legacy with { Source = invalid, Listings = [broken] }, default);
            Assert.Null(await store.Find(invalid, default));
        }
        foreach (var closures in new VenueClosure[][] { [null!], [new("Venue", Now, Now.AddMinutes(-15))] })
        {
            await store.Put(legacy with
            {
                Source = invalid, Details = new([], 0, 0) { Hours = new(Now, closures) }
            }, default);
            Assert.Null(await store.Find(invalid, default));
        }
        Assert.Equal(longUrl, (await store.Find(longUrl, default))!.Source);
        Assert.Equal(["Garden club", "Long"], (await store.Read(default)).Select(x => x.Title).Order().ToArray());
        clock.Advance(TimeSpan.FromHours(2));
        await store.Put(legacy with { CheckedAt = clock.GetUtcNow(), Listings = [] }, default);
        Assert.Equal("Long", Assert.Single(await store.Read(default)).Title);
        clock.Advance(TimeSpan.FromHours(46));
        Assert.Equal("Long", Assert.Single(await store.Read(default)).Title);
    }

    [Fact]
    public async Task LoadsOnlyChangedApprovedSourcesIncludingLegacyRowsAndNoticesRemoval()
    {
        var clock = new Clock(Now);
        const string one = "https://one.example/";
        const string two = "https://two.example/";
        const string revoked = "https://revoked.example/";
        using var cache = new PublicEventIndex(clock, new([Site(one), Site(two), Site(revoked) with { Approved = false }]));
        var stamps = new Dictionary<string, DateTimeOffset?> { [one] = Now, [two] = null, [revoked] = Now, ["https://removed.example"] = Now };
        var loads = new List<string[]>();
        Task<FeedSnapshot[]> Load(string[] keys, CancellationToken token)
        {
            loads.Add(keys);
            return Task.FromResult(keys.Select(key => new FeedSnapshot(key, stamps[key] ?? Now, null, null,
                [Event with { Title = key }])).ToArray());
        }
        Task<Listing[]> Read() => cache.Read(_ => Task.FromResult(stamps), Load, default);
        Assert.Equal(2, (await Read()).Length);
        Assert.Equal([one, two], Assert.Single(loads).Order().ToArray());
        clock.Advance(TimeSpan.FromMinutes(3));
        stamps[two] = clock.GetUtcNow();
        Assert.Equal(2, (await Read()).Length);
        Assert.Equal(two, Assert.Single(loads.Last()));
        clock.Advance(TimeSpan.FromMinutes(3));
        stamps.Remove(one);
        Assert.Equal(two, Assert.Single(await Read()).Title);
        Assert.Equal(2, loads.Count);
        clock.Advance(TimeSpan.FromMinutes(3));
        stamps[two] = clock.GetUtcNow().AddDays(1);
        Assert.Empty(await Read());
        Assert.Equal(3, loads.Count);
        // A check dated ahead of this clock counts once that time arrives.
        clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(two, Assert.Single(await Read()).Title);
        Assert.Equal(3, loads.Count);
    }

    [Fact]
    public async Task AnEmptySourceIsNotLoadedAgainUntilItChanges()
    {
        var clock = new Clock(Now);
        const string source = "https://one.example/";
        using var cache = new PublicEventIndex(clock, new([Site(source)]));
        var revision = "first";
        var loads = 0;
        var held = Array.Empty<FeedSnapshot>();
        Task<EventInventory> Read() => cache.ReadInventory(
            _ => Task.FromResult(new Dictionary<string, string?> { [source] = revision }),
            (_, _) => { loads++; return Task.FromResult(held); }, default);
        var empty = (await Read()).Upcoming.Value;
        clock.Advance(PublicEventIndex.CheckEvery);
        Assert.Same(empty, (await Read()).Upcoming.Value);
        Assert.Equal(1, loads);

        held = [new(source, clock.GetUtcNow(), null, null, [Event])];
        revision = "second";
        clock.Advance(PublicEventIndex.CheckEvery);
        Assert.Single((await Read()).Upcoming.Value);
        Assert.Equal(2, loads);
    }
}
