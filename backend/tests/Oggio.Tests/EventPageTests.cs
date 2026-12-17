// Acceptance Test
// Traces to: L2-293, L2-294, L2-295, L2-298, L2-299, L2-300, L2-301, L2-303, L2-304
// Description: Resolve public pages through refresh, omit private fields and expire finished occurrences.
using Oggio.Api;
using Oggio.Domain;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
namespace Oggio.Tests;

public class EventPageTests
{
    [Fact]
    public async Task FilmsHaveCanonicalAddressesAndAppearInTheSitemap()
    {
        await using var share = await new ShareSite().Start();
        using var visitor = share.Site.Browser();
        const string path = "/e/film--33856";
        Assert.Contains("https://oggio.ca" + path, await visitor.GetStringAsync("/sitemap.xml"));
        var page = await visitor.GetFromJsonAsync<JsonElement>("/api/event-pages/film--33856");
        Assert.Equal("film", page.GetProperty("kind").GetString());
        Assert.Contains("https://oggio.ca" + path, await visitor.GetStringAsync(path));
        Assert.Contains("Sitemap: https://oggio.ca/sitemap.xml", await visitor.GetStringAsync("/robots.txt"));
    }

    // L2-294, L2-295, L2-300
    [Fact]
    public async Task AnEventWithoutAListingStillHasAPublicAddress()
    {
        await using var share = await new ShareSite().Start();
        var item = ShareSite.Storytime() with { Url = "" };
        var id = await share.Listed(item);
        using var visitor = share.Site.Browser();
        var page = await visitor.GetFromJsonAsync<JsonElement>("/api/event-pages/" + id);
        Assert.Equal(EventPage.Slug(item), page.GetProperty("slug").GetString());
        Assert.False(page.TryGetProperty("url", out var url) && url.ValueKind == JsonValueKind.String);
        Assert.Equal("https://oggio.ca/e/" + EventPage.Slug(item), Oggio.Api.Share.ShareEvents.LinkTo(item));
    }

    // L2-293, L2-299, L2-301, L2-304
    [Fact]
    public async Task VisitorsAndCrawlersSeeOnlyPublicFacts()
    {
        await using var share = await new ShareSite().Start();
        var item = ShareSite.Storytime("Stories & songs") with { ImagePath = "/images/story.jpg" };
        var id = await share.Listed(item);
        var slug = EventPage.Slug(item);
        await using var db = share.Site.Database();
        db.EventDetails.Add(new() { EventId = id, Key = "summary", Value = "\"Read <together>\"" });
        db.EventDetails.Add(new() { EventId = id, Key = "future", Value = """{"internal":1}""" });
        await db.SaveChangesAsync();

        using var visitor = share.Site.Browser();
        Assert.Contains("https://oggio.ca/e/" + slug, await visitor.GetStringAsync("/sitemap.xml"));
        var page = await visitor.GetFromJsonAsync<JsonElement>("/api/event-pages/" + id);
        Assert.Equal(slug, page.GetProperty("slug").GetString());
        using var memberView = await share.Browser.GetAsync("/api/event-pages/" + slug);
        Assert.DoesNotContain("Set-Cookie", memberView.Headers.Select(x => x.Key));
        Assert.True(memberView.Headers.CacheControl?.Public);
        Assert.Equal(page.GetRawText(), await memberView.Content.ReadAsStringAsync());
        var details = page.GetProperty("details");
        Assert.Equal("Read <together>", details.GetProperty("summary").GetString());
        Assert.False(details.TryGetProperty("future", out _));
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.GetAsync($"/api/event-pages/{slug}/member")).StatusCode);
        using var family = await share.Browser.GetAsync($"/api/event-pages/{slug}/member");
        Assert.Equal(HttpStatusCode.OK, family.StatusCode);
        Assert.True(family.Headers.CacheControl?.NoStore);
        var facts = await family.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(facts.GetProperty("available").GetBoolean());
        Assert.False(facts.TryGetProperty("minutes", out var travel) && travel.ValueKind == JsonValueKind.Number);
        var html = await visitor.GetStringAsync("/e/" + slug + "?from=ForgedName");
        Assert.Contains("Stories &amp; songs", html);
        Assert.Contains("Read &lt;together&gt;", html);
        Assert.Contains("https://oggio.ca/images/story.jpg", html);
        Assert.DoesNotContain("ForgedName", html);
        Assert.Contains($"rel=\"canonical\" href=\"https://oggio.ca/e/{slug}\"", html);
        var missing = await visitor.GetAsync("/e/missing");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Contains("noindex", missing.Headers.GetValues("X-Robots-Tag"));
    }

    [Fact]
    public async Task FinishedPagesExpireExactlyOneMonthAfterTheEvent()
    {
        await using var share = await new ShareSite().Start();
        var item = ShareSite.Storytime();
        await share.Listed(item);
        using var visitor = share.Site.Browser();
        var slug = EventPage.Slug(item);
        share.Site.Clock.Advance(item.End - share.Site.Clock.GetUtcNow());
        var page = await visitor.GetFromJsonAsync<JsonElement>("/api/event-pages/" + slug);
        Assert.Equal("finished", page.GetProperty("status").GetString());
        share.Site.Clock.Advance(item.End.AddMonths(1) - item.End);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/e/" + slug)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/event-pages/" + slug)).StatusCode);
        Assert.DoesNotContain(slug, await visitor.GetStringAsync("/sitemap.xml"));
    }

    [Fact]
    public async Task CorrectedAndRetiredSessionsKeepTheirAddress()
    {
        await using var share = await new ShareSite().Start();
        var item = ShareSite.Storytime();
        var id = await share.Listed(item);
        var slug = EventPage.Slug(item);
        using var visitor = share.Site.Browser();
        var updated = item with { Title = "Animal tales", Start = item.Start.AddHours(1), End = item.End.AddHours(1) };
        await share.Listed(updated);
        var path = "/api/event-pages/" + slug;
        var page = await visitor.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(updated.Title, page.GetProperty("title").GetString());
        Assert.Equal(slug, page.GetProperty("slug").GetString());
        Assert.Equal(id, page.GetProperty("id").GetString());
        Assert.Equal(id.ToUpperInvariant(), TodayPlan.EventIdOf(updated with
        {
            OriginalOccurrence = new(item.Title, item.Start, item.Venue)
        }));
        share.Site.Clock.Advance(updated.End - share.Now);
        await share.Listed();
        page = await visitor.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("finished", page.GetProperty("status").GetString());
        share.Site.Clock.Advance(TimeSpan.FromDays(32));
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(path)).StatusCode);
    }

    [Fact]
    public void AddressAndExpiry()
    {
        var end = DateTimeOffset.Parse("2026-01-31T12:00:00Z");
        var item = new Listing("Art & Music", end.AddHours(-1), end, "City Hall", 43, -79, "", 0, 0, 99, [], null);
        Assert.Equal("art-music-city-hall-" + Verification.EventId(item)[..16], EventPage.Slug(item));
        Assert.True(EventPage.Visible(item, end.AddMonths(1).AddTicks(-1)));
        Assert.False(EventPage.Visible(item, end.AddMonths(1)));
    }

    [Theory]
    [InlineData("status", "cancelled", true)]
    [InlineData("status", "unknown", false)]
    [InlineData("summary", "Free admission", true)]
    [InlineData("script", "bad", false)]
    public void EditorialFields(string key, string value, bool allowed) =>
        Assert.Equal(allowed, EventPage.Valid(key, value));
}
