// Acceptance Test
// Traces to: L2-055, L2-056
// Description: Verify the Toronto reader reuses validators only for single-response feeds and reads the supported formats.
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Tests;

public class TorontoCalendarTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 10, 20, 0, 0, TimeSpan.Zero);
    private static readonly Source Recreation = new("Toronto", "toronto-drop-in",
        new("https://ckan0.cf.opendata.inter.prod-toronto.ca/api/3/action/datastore_search?resource_id=1"),
        "America/Toronto", true, "https://open.toronto.ca/open-data-licence/", []);
    private static readonly Source Library = Recreation with
    {
        Format = "toronto-library", Url = new("https://ckan0.cf.opendata.inter.prod-toronto.ca/api/3/action/datastore_search?resource_id=2")
    };
    private static readonly Registry Registry = new([Library, Recreation, Library with { Region = "Other" }]);
    private static readonly Listing Club = new("Book club", Now.AddHours(1), Now.AddHours(2), "Branch",
        43.61, -79.5, "https://tpl.bibliocommons.com/events/1", null, 6, 12, ["Books"], Now,
        Audience: "Ages 6–12", Category: "Reading", ChildRequired: true, Provider: "Toronto Public Library");
    private static readonly Listing Gym = Club with
    {
        Title = "Gym", Provider = "Toronto recreation", Url = "https://www.toronto.ca/facility",
        Category = "Sports", Price = 0
    };
    private sealed class PublicFeeds : IFeedStore
    {
        public int Reads { get; private set; }
        public FeedSnapshot? LibraryData { get; set; } = new(Library.Url.AbsoluteUri, Now.AddHours(-1), "private-tag", null,
            [Club, Club with { Start = Club.Start.AddDays(1), End = Club.End.AddDays(1) },
             Club with { Start = Now.AddDays(-1) }, Club with { Start = Now.AddDays(30) }]);

        public Task<FeedSnapshot?> Find(string url, CancellationToken token)
        {
            Reads++;
            if (url == Library.Url.AbsoluteUri) return Task.FromResult(LibraryData);
            Assert.Equal(Recreation.Url.AbsoluteUri, url);
            return Task.FromResult<FeedSnapshot?>(new(url, Now, null, null, [Gym]));
        }
        public Task<DateTimeOffset?[]> Revisions(string[] urls, CancellationToken token) => Task.FromResult(urls
            .Select(url => url == Library.Url.AbsoluteUri ? LibraryData?.CheckedAt : Now).ToArray());
        public Task Put(FeedSnapshot snapshot, CancellationToken token) => throw new InvalidOperationException();
    }

    private sealed class Subscriptions : IFeedStore
    {
        public Dictionary<string, FeedSnapshot> Data { get; } = [];
        public int Reads { get; private set; }
        public Task<FeedSnapshot?> Find(string url, CancellationToken token)
        {
            Reads++;
            return Task.FromResult(Data.GetValueOrDefault(url));
        }
        public Task<DateTimeOffset?[]> Revisions(string[] urls, CancellationToken token) =>
            Task.FromResult(urls.Select(url => Data.GetValueOrDefault(url)?.CheckedAt).ToArray());
        public Task Put(FeedSnapshot snapshot, CancellationToken token) => throw new InvalidOperationException();
    }

    [Fact]
    public async Task EachLibraryHasASeparateCacheAndNoRequestCanChooseAnUpstreamUrl()
    {
        var registry = Oggio.Application.Discovery.Registry.Load();
        var feeds = new Subscriptions();
        var clock = new Clock(Now);
        foreach (var library in PublicLibrary.Approved)
        {
            var key = Assert.Single(CalendarExport.Sources(registry, library)).Url.AbsoluteUri;
            var session = Club with { Provider = library.Provider, Url = $"https://{library.Host}/event/15" };
            feeds.Data.Add(key, new(key, Now, null, null, [session]));
        }
        await using var host = new FamilyHost();
        await using var app = host.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton(registry);
            services.AddSingleton<IFeedStore>(feeds);
        }));
        using var client = app.CreateClient();
        foreach (var library in PublicLibrary.Approved)
        {
            var url = $"/calendars/{library.Key}-v1.json";
            using var file = await client.GetAsync(url);
            file.EnsureSuccessStatusCode();
            Assert.True(file.Headers.CacheControl?.Public);
            Assert.False(file.Headers.Contains("Set-Cookie"));
            var content = await file.Content.ReadAsStringAsync();
            Assert.Contains(library.Provider, content);
            Assert.Contains(library.Host + "/event/15", content);
            Assert.DoesNotContain("/feeds", content);
            Assert.Equal(content, await client.GetStringAsync(url));
        }
        using var unknown = await client.GetAsync("/calendars/other-v1.json");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(PublicLibrary.Approved.Count, feeds.Reads);
        Assert.Empty(host.Store.Families);
    }

    [Theory]
    [InlineData("https://bramlib.libnet.info/feeds")]
    [InlineData("https://calendar.wpl.ca/event/123")]
    [InlineData("https://bramlib.libnet.info/event/1?token=personal")]
    [InlineData("https://bramlib.libnet.info/event/12#fragment")]
    public async Task DoesNotPublishOtherSitesOrRoutes(string url)
    {
        var registry = Oggio.Application.Discovery.Registry.Load();
        var library = PublicLibrary.Approved.Single(x => x.Key == "brampton");
        var feeds = new Subscriptions();
        var key = CalendarExport.Sources(registry, library).Single().Url.AbsoluteUri;
        var session = Club with { Provider = library.Provider, Url = url };
        feeds.Data.Add(key, new(key, Now, null, null, [session]));
        await Assert.ThrowsAsync<InvalidDataException>(() => CalendarExport.Create(registry, feeds, Now, default, library));
    }

    [Fact]
    public async Task DoesNotPublishSessionsWithUncertainOpeningHours()
    {
        var feeds = new PublicFeeds();
        var data = feeds.LibraryData!;
        feeds.LibraryData = data with { Listings = [Club with { HoursUncertain = true }] };
        var export = await CalendarExport.Create(Registry, feeds, Now, default);
        using var document = JsonDocument.Parse(export.Bytes);
        Assert.Equal(1, document.RootElement.GetProperty("count").GetInt32());
        Assert.DoesNotContain(Club.Title, document.RootElement.GetRawText());
    }

    [Fact]
    public async Task PackagesOnlyTheUpcomingPublicCityFactsWithTheEarlierObservationTime()
    {
        var data = await CalendarExport.Create(Registry, new PublicFeeds(), Now, default);
        Assert.Equal(Now.AddHours(47), data.ExpiresAt);
        using var document = JsonDocument.Parse(data.Bytes);
        var result = document.RootElement;
        Assert.Equal(1, result.GetProperty("version").GetInt32());
        Assert.Equal(Now.AddHours(-1), result.GetProperty("asOf").GetDateTimeOffset());
        Assert.Equal(3, result.GetProperty("count").GetInt32());
        var groups = result.GetProperty("events");
        Assert.Equal(2, groups.GetArrayLength());
        Assert.Equal(2, groups[0].GetProperty("times").GetArrayLength());
        Assert.Equal("2026-07-10T17:00:00-04:00", groups[0].GetProperty("times")[0][0].GetString());
        Assert.Equal(6, groups[0].GetProperty("details").GetProperty("minAge").GetInt32());
        foreach (var field in new[] { "private-tag", "ckan0", "latitude", "longitude", "verifiedAt", "interests", "mapping" })
            Assert.DoesNotContain(field, result.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReusesOnlyThePublicFileWithoutAHouseholdAndFailsClosedWhenDataExpires()
    {
        var clock = new Clock(Now);
        var feeds = new PublicFeeds();
        await using var host = new FamilyHost();
        await using var app = host.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton(Registry);
            services.AddSingleton<IFeedStore>(feeds);
        }));
        using var client = app.CreateClient();
        const string url = "/toronto-v1.json";
        using var file = await client.GetAsync(url);
        file.EnsureSuccessStatusCode();
        Assert.Equal("application/json", file.Content.Headers.ContentType?.MediaType);
        Assert.True(file.Headers.CacheControl?.Public);
        Assert.False(file.Headers.Contains("Set-Cookie"));
        Assert.Equal(TimeSpan.FromMinutes(15), file.Headers.CacheControl?.MaxAge);
        Assert.Equal(TimeSpan.FromMinutes(1), file.Headers.CacheControl?.SharedMaxAge);
        Assert.True(file.Headers.CacheControl?.MustRevalidate);
        Assert.Contains("Book club", await file.Content.ReadAsStringAsync());
        Assert.Empty(host.Store.Families);

        using var compressed = new HttpRequestMessage(HttpMethod.Get, url);
        compressed.Headers.AcceptEncoding.ParseAdd("gzip");
        compressed.Headers.Add("Cookie", "__Host-oggio=unrelated");
        using var next = await client.SendAsync(compressed);
        Assert.Equal("gzip", Assert.Single(next.Content.Headers.ContentEncoding));
        Assert.Contains("Accept-Encoding", next.Headers.Vary);
        await using (var body = new System.IO.Compression.GZipStream(await next.Content.ReadAsStreamAsync(),
            System.IO.Compression.CompressionMode.Decompress))
            Assert.Equal(await file.Content.ReadAsStringAsync(), await new StreamReader(body).ReadToEndAsync());
        using var declined = new HttpRequestMessage(HttpMethod.Get, url);
        declined.Headers.AcceptEncoding.ParseAdd("gzip;q=0");
        using var plain = await client.SendAsync(declined);
        Assert.Empty(plain.Content.Headers.ContentEncoding);
        Assert.Equal(file.Headers.ETag, next.Headers.ETag);
        client.DefaultRequestHeaders.IfNoneMatch.Add(file.Headers.ETag!);
        using var unchanged = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.NotModified, unchanged.StatusCode);
        Assert.Equal(2, feeds.Reads);
        clock.Advance(TimeSpan.FromHours(47));
        using var failed = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
        Assert.True(failed.Headers.CacheControl?.NoStore);
        Assert.Equal(TimeSpan.FromSeconds(20), failed.Headers.RetryAfter?.Delta);
        Assert.DoesNotContain("Book club", await failed.Content.ReadAsStringAsync());
        Assert.Empty(host.Store.Families);
    }

    [Fact]
    public async Task CoalescesReadsLimitsTheLifetimeAndRechecksAMissingPublicFeed()
    {
        var feeds = new PublicFeeds();
        var clock = new Clock(Now);
        using var cache = new PublishedCalendarCache(Registry, clock);
        var saved = feeds.LibraryData!;
        feeds.LibraryData = null;
        Assert.Null(await cache.Read(feeds, default));
        feeds.LibraryData = saved with { CheckedAt = Now.AddHours(-48).AddMinutes(4) };
        Assert.Null(await cache.Read(feeds, default));
        clock.Advance(TimeSpan.FromSeconds(21));
        var reads = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => cache.Read(feeds, default)));
        Assert.Equal(3, feeds.Reads);
        Assert.All(reads, result => Assert.Same(reads[0], result));
        Assert.Equal(Now.AddMinutes(4), reads[0]?.RecheckAt);
        clock.Advance(TimeSpan.FromMinutes(4));
        Assert.Null(await cache.Read(feeds, default));
    }

    [Fact]
    public async Task RequiresBothApprovedCitySourcesAndDeclinesExpiredOrMisattributedFiles()
    {
        Assert.Throws<InvalidDataException>(() => CalendarExport.Sources(new([Library, Recreation with { Approved = false }])));
        var feeds = new PublicFeeds();
        var snapshot = feeds.LibraryData!;
        foreach (var bad in new FeedSnapshot?[]
        {
            null, snapshot with { CheckedAt = Now.AddDays(-2) }, snapshot with { GeneratedAt = Now.AddDays(-3) },
            snapshot with { Source = Recreation.Url.AbsoluteUri }, snapshot with { Listings = [Gym] },
            snapshot with { Listings = [Club with { Url = "https://elsewhere.example/" }] }
        })
        {
            feeds.LibraryData = bad;
            await Assert.ThrowsAsync<InvalidDataException>(() => CalendarExport.Create(Registry, feeds, Now, default));
        }
    }
}
