// Acceptance Test
// Traces to: L2-295, L2-296, L2-299, L2-301
// Description: An event's calendar file, the household's reason it fits, the document a link preview reads, the sitemap and the public rate limit.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Tests;

public sealed class EventLinkTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);
    private static readonly Listing Swim = new("Swimming", Now.AddHours(3), Now.AddHours(4), "Pool", 43.65, -79.38,
        "https://example.org/swim", 0, 0, 120, ["Swimming"], Now);
    private static readonly Listing Odd = new("Tom & \"Jerry\" <script>alert(1)</script>", Now.AddDays(2), Now.AddDays(2).AddHours(1),
        "Hall; East, \"A\"", 43.65, -79.38, "https://example.org/odd", 6, 0, 120, [], Now) { UnknownEnd = true };
    private static readonly Listing Over = new("Chess", Now.AddDays(-3), Now.AddDays(-3).AddHours(1), "Library", 43.65, -79.38,
        "https://example.org/chess", null, 0, 120, [], Now.AddDays(-4));

    private const string Shell = """
        <!doctype html>
        <html lang="en">
          <head>
            <meta charset="utf-8" />
            <title>Events in GTA | Oggio</title>
            <meta
              name="description"
              content="Events and things to do in the GTA."
            />
            <link rel="canonical" href="https://oggio.ca/" />
            <meta property="og:type" content="website" />
            <meta property="og:site_name" content="Oggio" />
            <meta property="og:url" content="https://oggio.ca/" />
            <meta property="og:title" content="Events in GTA | Oggio" />
            <meta property="og:image" content="https://oggio.ca/og-image.png" />
            <meta property="og:image:alt" content="Oggio" />
            <meta name="twitter:card" content="summary_large_image" />
            <meta name="twitter:title" content="Events in GTA | Oggio" />
            <base href="/" />
          </head>
          <body><og-root></og-root></body>
        </html>
        """;

    private sealed class Stored(params Listing[] data) : FakeListings(data), IListings
    {
        private readonly CalendarInventory inventory = new(data, [])
        {
            Upcoming = new([.. data.Where(item => item.End > Now).Select(item => new KnownEvent(item, Now.AddHours(-2)))]),
            Ended = new([.. data.Where(item => item.End <= Now).Select(item => new KnownEvent(item, Now.AddDays(-4)))])
        };
        public Task<CalendarInventory> ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }

    private sealed class Host(int allowed = int.MaxValue) : FamilyHost(new Stored(Swim, Odd, Over))
    {
        private readonly string root = Directory.CreateTempSubdirectory("oggio-shell").FullName;
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            File.WriteAllText(Path.Combine(root, "index.html"), Shell);
            builder.UseWebRoot(root).ConfigureServices(services =>
                services.AddSingleton(provider => new EventPageLimiter(provider.GetRequiredService<TimeProvider>(), allowed)));
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) Directory.Delete(root, true);
        }
    }

    private static string Short(Listing item) => Verification.EventId(item)[..16];
    private static string Slug(Listing item) => EventAddress.Slug(item.Title, item.Venue, Verification.EventId(item));

    private static async Task<HttpClient> Finished(FamilyHost host, string interest = "Swimming")
    {
        var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        var answers = new Dictionary<string, object>
        {
            ["about"] = new { name = "Ada", home = "kids" },
            ["children"] = new { children = new[] { new { name = "Mia", age = 6, interests = new[] { interest } } } },
            ["faith"] = new { faith = (string?)null }, ["location"] = new { place = "Toronto" },
            ["driving"] = new { cars = 1, minutes = 30 }, ["commitments"] = new { }
        };
        foreach (var (key, values) in answers) (await browser.PutAsJsonAsync("/api/steps/" + key, values)).EnsureSuccessStatusCode();
        return browser;
    }

    // L2-295 criterion 3, L2-301 criterion 1.
    [Fact]
    public async Task TheCalendarFileHoldsOneEventInUtcWithItsAddress()
    {
        await using var host = new Host();
        using var visitor = host.Browser();
        var answer = await visitor.GetAsync($"/api/events/{Short(Swim)}/calendar.ics");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal("text/calendar", answer.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", answer.Content.Headers.ContentDisposition?.DispositionType);
        Assert.True(answer.Headers.CacheControl is { Public: true } cache && cache.MaxAge == TimeSpan.FromSeconds(60));
        Assert.NotNull(answer.Headers.ETag);
        Assert.False(answer.Headers.Contains("Set-Cookie"));
        var text = await answer.Content.ReadAsStringAsync();
        Assert.Single(Regex.Matches(text, "BEGIN:VEVENT"));
        Assert.Contains("SUMMARY:Swimming\r\n", text);
        Assert.Contains("DTSTART:20260711T150000Z\r\n", text);
        Assert.Contains("DTEND:20260711T160000Z\r\n", text);
        Assert.Contains("LOCATION:Pool\r\n", text);
        Assert.Contains($"URL:https://oggio.ca/e/{Slug(Swim)}\r\n", text);
        Assert.EndsWith("END:VCALENDAR\r\n", text);
    }

    [Fact]
    public async Task AnUnlistedEndLastsOneHourAndTextIsEscaped()
    {
        await using var host = new Host();
        using var visitor = host.Browser();
        var text = (await visitor.GetStringAsync($"/api/events/{Short(Odd)}/calendar.ics")).Replace("\r\n ", "");
        Assert.Contains("DTSTART:20260713T120000Z\r\nDTEND:20260713T130000Z\r\n", text);
        Assert.Contains("LOCATION:Hall\\; East\\, \"A\"\r\n", text);
        Assert.All(text.Split("\r\n"), line => Assert.True(System.Text.Encoding.UTF8.GetByteCount(line) <= 200));
    }

    [Fact]
    public async Task AFinishedOrUnknownEventHasNoCalendarFile()
    {
        await using var host = new Host();
        using var visitor = host.Browser();
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/api/events/{Short(Over)}/calendar.ics")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/events/0123456789abcdef/calendar.ics")).StatusCode);
    }

    // L2-296 criteria 4 and 5, L2-301 criterion 3.
    [Fact]
    public async Task AHouseholdGetsTheReasonTodayWouldGiveAndItsOwnTravelTime()
    {
        await using var host = new Host();
        using var family = await Finished(host);
        var today = JsonDocument.Parse(await family.GetStringAsync("/api/today")).RootElement.GetProperty("picks")[0];
        var answer = await family.GetAsync($"/api/events/{Short(Swim)}/fit");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.True(answer.Headers.CacheControl is { Private: true, NoStore: true });
        var fit = JsonDocument.Parse(await answer.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(today.GetProperty("reason").GetString(), fit.GetProperty("reason").GetString());
        Assert.Equal(today.GetProperty("minutes").GetInt32(), fit.GetProperty("minutes").GetInt32());
        Assert.Equal("car", fit.GetProperty("mode").GetString());
        // The public answer never holds it.
        Assert.DoesNotContain("reason", await family.GetStringAsync("/api/events/" + Short(Swim)));
    }

    [Fact]
    public async Task FitNeedsAHouseholdAndAnEventThatFits()
    {
        await using var host = new Host();
        using var visitor = host.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync($"/api/events/{Short(Swim)}/fit")).StatusCode);
        using var family = await Finished(host);
        Assert.Equal(HttpStatusCode.NotFound, (await family.GetAsync("/api/events/0123456789abcdef/fit")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await family.GetAsync($"/api/events/{Short(Over)}/fit")).StatusCode);
        using var unfinished = host.Browser();
        (await unfinished.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NoContent, (await unfinished.GetAsync($"/api/events/{Short(Swim)}/fit")).StatusCode);
    }

    private static string? Tag(string html, string pattern) =>
        Regex.Match(html, pattern, RegexOptions.Singleline) is { Success: true } match ? WebUtility.HtmlDecode(match.Groups[1].Value) : null;
    private static string? Meta(string html, string name) =>
        Tag(html, $"<meta (?:name|property)=\"{Regex.Escape(name)}\" content=\"([^\"]*)\"");

    // L2-299 criteria 1, 2, 3 and 5.
    [Fact]
    public async Task TheDocumentNamesTheEventBeforeAnyScriptRuns()
    {
        await using var host = new Host();
        using var visitor = host.Browser();
        var answer = await visitor.GetAsync("/e/" + Slug(Swim));
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal("text/html", answer.Content.Headers.ContentType?.MediaType);
        Assert.True(answer.Headers.CacheControl is { Public: true } cache && cache.MaxAge == TimeSpan.FromSeconds(60));
        Assert.NotNull(answer.Headers.ETag);
        Assert.False(answer.Headers.Contains("Set-Cookie"));
        var html = await answer.Content.ReadAsStringAsync();
        var address = "https://oggio.ca/e/" + Slug(Swim);
        Assert.Equal("Swimming · Sat 11 July | Oggio", Tag(html, "<title>(.*?)</title>"));
        Assert.Single(Regex.Matches(html, "<title>"));
        Assert.Equal("Sat 11 July · 11:00 AM · Pool · Free", Meta(html, "description"));
        Assert.Equal("Swimming · Sat 11 July | Oggio", Meta(html, "og:title"));
        Assert.Equal(Meta(html, "description"), Meta(html, "og:description"));
        Assert.Equal(address, Meta(html, "og:url"));
        Assert.Equal("website", Meta(html, "og:type"));
        Assert.Equal(Meta(html, "og:title"), Meta(html, "twitter:title"));
        Assert.Equal(Meta(html, "description"), Meta(html, "twitter:description"));
        Assert.Equal("https://oggio.ca/og-image.png", Meta(html, "og:image"));
        Assert.Equal(address, Tag(html, "<link rel=\"canonical\" href=\"([^\"]*)\""));
        Assert.Single(Regex.Matches(html, "rel=\"canonical\""));
        Assert.Single(Regex.Matches(html, "property=\"og:title\""));
        Assert.Null(Meta(html, "robots"));
        Assert.Contains("<og-root></og-root>", html);
        Assert.Contains("og:site_name", html);
    }

    // L2-293 criterion 3.
    [Fact]
    public async Task OtherWordsStillOpenTheEventAndTheCanonicalLinkIsCurrent()
    {
        await using var host = new Host();
        using var visitor = host.Browser();
        var html = await visitor.GetStringAsync("/e/old-words-" + Short(Swim));
        Assert.Equal("https://oggio.ca/e/" + Slug(Swim), Tag(html, "<link rel=\"canonical\" href=\"([^\"]*)\""));
        Assert.Contains("https://oggio.ca/e/" + Slug(Swim), await visitor.GetStringAsync("/e/" + Short(Swim)));
    }

    // L2-299 criterion 7.
    [Fact]
    public async Task MarkupInATitleOrVenueAddsNoTag()
    {
        await using var host = new Host();
        using var visitor = host.Browser();
        var html = await visitor.GetStringAsync("/e/" + Slug(Odd));
        Assert.DoesNotContain("<script>alert", html);
        Assert.Equal("Tom & \"Jerry\" <script>alert(1)</script> · Mon 13 July | Oggio", Meta(html, "og:title"));
        Assert.Equal("Mon 13 July · 8:00 AM · Hall; East, \"A\" · From $6", Meta(html, "description"));
        Assert.Equal(Regex.Matches(Shell, "<meta").Count + 4, Regex.Matches(html, "<meta").Count);
    }

    // L2-299 criteria 4 and 5.
    [Fact]
    public async Task AnUnknownAddressIsNotFoundWithDefaultTagsAndNoIndex()
    {
        await using var host = new Host();
        using var visitor = host.Browser();
        foreach (var slug in new[] { "nothing-0123456789abcdef", "not-an-address" })
        {
            var answer = await visitor.GetAsync("/e/" + slug);
            Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
            var html = await answer.Content.ReadAsStringAsync();
            Assert.Equal("Events in GTA | Oggio", Tag(html, "<title>(.*?)</title>"));
            Assert.Equal("noindex", Meta(html, "robots"));
            Assert.Contains("<og-root></og-root>", html);
        }
        // A finished event keeps its page and may be indexed.
        var over = await visitor.GetAsync("/e/" + Slug(Over));
        Assert.Equal(HttpStatusCode.OK, over.StatusCode);
        Assert.Null(Meta(await over.Content.ReadAsStringAsync(), "robots"));
    }

    // L2-299 criterion 6.
    [Fact]
    public async Task TheSitemapListsEveryUpcomingEventAndRobotsNamesIt()
    {
        await using var host = new Host();
        using var visitor = host.Browser();
        var answer = await visitor.GetAsync("/sitemap.xml");
        Assert.Equal("application/xml", answer.Content.Headers.ContentType?.MediaType);
        var map = System.Xml.Linq.XDocument.Parse(await answer.Content.ReadAsStringAsync());
        System.Xml.Linq.XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var listed = map.Root!.Elements(ns + "url").ToDictionary(url => url.Element(ns + "loc")!.Value, url => url.Element(ns + "lastmod")!.Value);
        Assert.Equal(new[] { "https://oggio.ca/e/" + Slug(Swim), "https://oggio.ca/e/" + Slug(Odd) }.Order(), listed.Keys.Order());
        Assert.All(listed.Values, value => Assert.Equal("2026-07-11T10:00:00Z", value));
        var robots = await visitor.GetStringAsync("/robots.txt");
        Assert.Contains("Sitemap: https://oggio.ca/sitemap.xml", robots);
        Assert.Contains("Disallow: /api/", robots);
    }

    // L2-301 criterion 5.
    [Fact]
    public async Task OneAddressIsRefusedAfterItsAllowanceAndOthersAreNot()
    {
        await using var host = new Host(allowed: 120);
        using var visitor = host.Browser();
        visitor.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.9");
        var paths = new[] { "/api/events/" + Short(Swim), "/e/" + Slug(Swim), $"/api/events/{Short(Swim)}/calendar.ics" };
        for (var i = 0; i < 120; i++) Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(paths[i % 3])).StatusCode);
        var refused = await visitor.GetAsync(paths[0]);
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(60, int.Parse(refused.Headers.GetValues("Retry-After").Single()));
        Assert.Equal(HttpStatusCode.TooManyRequests, (await visitor.GetAsync(paths[1])).StatusCode);
        // Area lists and other visitors are untouched.
        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await visitor.GetAsync("/api/events/areas")).StatusCode);
        using var other = host.Browser();
        other.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.10");
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync(paths[0])).StatusCode);
        ((Clock)host.Services.GetRequiredService<TimeProvider>()).Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(paths[0])).StatusCode);
    }
}
