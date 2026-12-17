// Acceptance Test L2-293, L2-298, L2-303, L2-304
using Oggio.Api;
using Oggio.Domain;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
namespace Oggio.Tests;

public class EventPageTests
{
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
        var details = page.GetProperty("details");
        Assert.Equal("Read <together>", details.GetProperty("summary").GetString());
        Assert.False(details.TryGetProperty("future", out _));
        Assert.Equal(HttpStatusCode.NoContent, (await visitor.GetAsync($"/api/event-pages/{slug}/member")).StatusCode);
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


