// Acceptance Test
// Traces to: L2-054, L2-056, L2-370
// Description: Verify the registry rejects broad or invalid scopes and follows only approved event paths once.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class LinkIndexTests
{
    internal static readonly Source Site = new("Local", "local-schema", new("https://events.example/whats-on/"),
        "America/Toronto", true, "https://events.example/terms", new() { ["Hall"] = new(43.6, -79.6) })
        { DetailPath = "/events/" };

    [Fact]
    public void RegistryRejectsBroadOrInvalidScopesAndProductionHasNoDatedEventRoots()
    {
        static Registry Load(Source source)
        {
            using var data = new MemoryStream(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(data);
        }
        Assert.Throws<InvalidDataException>(() => Load(Site with { DetailPath = "/" }));
        Assert.Throws<InvalidDataException>(() => Load(Site with { DetailPath = "/events/../" }));
        Assert.Throws<InvalidDataException>(() => Load(Site with { DetailPath = "/", DetailSuffixes = [""] }));
        Assert.Throws<InvalidDataException>(() => Load(Site with { Format = "jsonld" }));
        Assert.Throws<InvalidDataException>(() => Load(Site with { ConfirmStarts = true }));
        Assert.Throws<InvalidDataException>(() => Load(Site with { CategoryPath = "/unrelated/../" }));
        Assert.Throws<InvalidDataException>(() => Load(Site with { CategoryPath = Site.DetailPath }));
        Assert.Throws<InvalidDataException>(() => Load(Site with { Format = "local-program", ConfirmStarts = true, DetailPath = null }));
        Assert.Throws<InvalidDataException>(() => Load(Site with { NewVenues = new(-90, 90, -180, 180) }));
        foreach (var source in Registry.Load(includeLocal: true).Sources.Where(s => s.Format.StartsWith("local-")))
        {
            Assert.DoesNotMatch(@"\b20\d{2}\b|eventdate=|schedule=", source.Url.AbsoluteUri);
            Assert.DoesNotContain("/event/", source.Url.AbsolutePath);
        }
    }

    [Theory]
    [InlineData("downeysfarm.com", "harvestfest", "Downey's Farm")]
    [InlineData("www.rbg.ca", "pollinator-week", "Hendrie Park")]
    public async Task NewlyLinkedNonWinterSeriesNeedsNoNewAdapter(string host, string slug, string venue)
    {
        var source = Registry.Load(includeLocal: true).Sources.Single(s => s.Url.Host == host);
        var pages = new Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2033, 8, 4, 10, 0, 0, TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [new LocalProgramAdapter()], Infrastructure.LocalData.Load(),
            clock, new LinkIndex());
        var path = source.DetailPath + slug + "/";
        pages.Bodies[source.Url.AbsolutePath] = $"<a href='/checkout/'>Skip</a><a href='{path}'>New series</a></html>";
        pages.Bodies[path] = $$"""
            <script type="application/ld+json">
            {"@type":"Event","name":"Birding workshop","description":"All ages welcome",
             "startDate":"2033-08-05T10:00","endDate":"2033-08-05T12:00",
             "location":{"name":"{{venue}}"} }
            </script></html>
            """;
        await handler.Handle(new(source), default);
        Assert.Equal(2, pages.Visits.Count);
        var session = Assert.Single(store.Latest!.Listings);
        Assert.True(session.FitsAges([9]));
        Assert.Contains("Animals", session.Interests);
        Assert.Contains("Nature walks", session.Interests);
    }

    [Fact]
    public void OnlyFollowsApprovedEventPathsOnce()
    {
        var links = new LinkIndex().Details(Site, """
            <a href="/events/early-show/">Show</a><a href="/events/early-show">Repeat</a>
            <a href="/events/tickets/checkout/">Checkout</a><a href="/events/new-show?redirect=home">Link</a>
            <a href="/events/../private">Other</a><a href="/events/hidden%2Fpath">Hidden</a>
            <a href="https://events.example.attacker.org/events/show">External</a>
            <a href="//other.example/events/show">Other</a><a href="http://events.example/events/test">HTTP</a>
            <a href="https://events.example:8443/events/test">Port</a>
            <a href="/events/skip" rel="nofollow">Skip</a><a href="/event/show/">Wrong path</a>
            <a href="https://events.example/events/late-show/">Late</a></html>
            """);
        Assert.Equal(["/events/early-show/", "/events/late-show/"], links.Select(x => x.Url.AbsolutePath));
        Assert.Throws<InvalidDataException>(() => new LinkIndex().Details(Site, "<html>"));
        Assert.Throws<InvalidDataException>(() => new LinkIndex().Details(Site,
            "<meta name=robots content=nofollow><a href='/events/example'>None</a></html>"));
        Assert.Throws<InvalidDataException>(() => new LinkIndex().Details(Site,
            "<meta name=ROBOTS content=none><a href='/events/example'>None</a></html>"));
    }

    internal class Pages : IFetcher
    {
        public string? Tag { get; init; }
        public Dictionary<string, string> Bodies { get; } = [];
        public List<Uri> Visits { get; } = [];
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            Assert.Null(previous);
            Visits.Add(source.Url);
            return Task.FromResult<Download?>(Bodies.TryGetValue(source.Url.PathAndQuery, out var body) ? new(body, Tag) : null);
        }
    }

    [Fact]
    public async Task PagesUsePublisherNumberingAndOnlyAcceptMappedOrBoundedVenues()
    {
        var pages = new Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2030, 3, 1, 10, 0, 0, TimeSpan.Zero));
        var source = Site with { DetailPath = null, NewVenues = new(43.5, 43.8, -79.8, -79.4) };
        var handler = new RefreshHandler(store, pages, [new LocalSchemaAdapter()], Infrastructure.LocalData.Load(), clock);
        pages.Bodies["/whats-on/"] = """
            <a href="?page=2#events">More</a><a href="//elsewhere.example/?page=2">Skip</a></html>
            """;
        pages.Bodies["/whats-on/?page=2"] = """
            <script type="application/ld+json">
            {"@type":"ItemList","itemListElement":[
             {"item":{"@type":"TheaterEvent","name":"Spring","startDate":"2030-03-05T14:00","endDate":"2030-03-05T16:00",
              "url":"/spring","location":{"name":"New venue","geo":{"latitude":43.7,"longitude":-79.7}},
              "description":"All ages 12 and up"}},
             {"item":{"@type":"Event","name":"Wrong","startDate":"2030-03-05T14:00","endDate":"2030-03-05T16:00",
              "url":"/wrong","location":{"name":"Hall","geo":{"latitude":43.7,"longitude":-79.7}}}},
             {"item":{"@type":"Event","name":"Outside","startDate":"2030-03-05T14:00","endDate":"2030-03-05T16:00",
              "url":"/far","location":{"name":"Far away","geo":{"latitude":44.7,"longitude":-79.7}}}}
            ]}</script></html>
            """;
        await handler.Handle(new(source), default);
        var result = Assert.Single(store.Latest!.Listings);
        Assert.Equal("New venue", result.Venue);
        Assert.Contains("Theatre", result.Interests);
        Assert.False(result.FitsAges([7]));
        Assert.Equal(2, pages.Visits.Count);
    }

    [Fact]
    public async Task RotatesThroughLargeSourcesAndNeverRenewsUnseenOrUnavailablePages()
    {
        var pages = new Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2030, 6, 12, 10, 0, 0, TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [new LocalSchemaAdapter()], Infrastructure.LocalData.Load(),
            clock, new LinkIndex());
        var paths = Enumerable.Range(1, 12).Select(i => $"/events/show-{i}/").ToArray();
        pages.Bodies["/whats-on/"] = string.Concat(paths.Select(path => $"<a href='{path}'>Show</a>")) + "</html>";
        foreach (var path in paths)
            pages.Bodies[path] = $$$"""
                <script type="application/ld+json">
                {"@type":"MusicEvent","name":"{{{path}}}","startDate":"2030-06-17T14:00","endDate":"2030-06-17T16:00",
                 "location":{"name":"Hall"},"description":"All ages welcome"}</script></html>
                """;
        await handler.Handle(new(Site), default);
        Assert.Equal(8, store.Latest!.Listings.Length);
        Assert.Equal(9, pages.Visits.Count);
        clock.Advance(TimeSpan.FromHours(2));
        pages.Bodies.Remove(paths[0]);
        await handler.Handle(new(Site), default);
        var updated = store.Latest!;
        Assert.Equal(11, updated.Listings.Length);
        Assert.Equal(3, updated.Listings.Count(item => item.VerifiedAt != null));
        Assert.Equal("partial", FeedHealth.Success(updated, null).Status(clock.GetUtcNow()));
        Assert.DoesNotContain(updated.Listings, item => item.Title == paths[0]);
        // Pages read 48 hours ago keep their events, still unverified (L2-370).
        clock.Advance(TimeSpan.FromHours(46));
        Assert.Equal(11, Verification.Merge([updated], clock.GetUtcNow()).Length);
        Assert.Equal(3, Verification.Merge([updated], clock.GetUtcNow()).Count(item => item.VerifiedAt != null));
    }

    [Fact]
    public async Task RechecksDetailsIndependentlyOfIndexAndPreservesSnapshotOnFailure()
    {
        var pages = new Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2030, 6, 12, 10, 0, 0, TimeSpan.Zero));
        var handler = new RefreshHandler(store, pages, [new LocalSchemaAdapter()], Infrastructure.LocalData.Load(),
            clock, new LinkIndex());
        pages.Bodies["/whats-on/"] = "<a href='/events/show/'>June show</a></html>";
        pages.Bodies["/events/show/"] = """
            <script type="application/ld+json">
            {"@type":"MusicEvent","name":"Afternoon","startDate":"2030-06-13T14:00","endDate":"2030-06-13T16:00",
             "location":{"name":"Hall"},"description":"All ages welcome"}</script></html>
            """;
        await handler.Handle(new(Site), default);
        var first = store.Latest!;
        var show = Assert.Single(first.Listings);
        Assert.Contains("Live music", show.Interests);
        Assert.True(show.FitsAges([8]));
        clock.Advance(TimeSpan.FromHours(2));
        var body = pages.Bodies["/events/show/"];
        pages.Bodies.Remove("/events/show/");
        await Assert.ThrowsAsync<InvalidDataException>(() => handler.Handle(new(Site), default));
        Assert.Same(first, store.Latest);
        pages.Bodies["/events/show/"] = body.Replace("All ages welcome", "Adults only, must be 21");
        await handler.Handle(new(Site), default);
        var updated = Assert.Single(store.Latest!.Listings);
        Assert.False(updated.FitsAges([8]));
        Assert.False(updated.FitsAges([19]));
        Assert.True(updated.FitsAges([21]));
        Assert.Equal(6, pages.Visits.Count);
    }
}
