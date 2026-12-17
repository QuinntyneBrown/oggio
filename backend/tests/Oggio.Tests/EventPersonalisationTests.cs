// Acceptance Test
// Traces to: L2-309, L2-311, L2-312, L2-315
// Description: Related events use household choices before taking three. Public IDs resolve to the same occurrence as Today.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Tests;

public class EventPersonalisationTests
{
    [Fact]
    public async Task APrivateRowRefillsAfterHidingAndDisappearsWhenThin()
    {
        await using var family = await new MorningEmailTests.Morning().Start();
        await family.Listings("Family swim", "Water games", "Dive in", "Splash club", "Lanes");
        family.Site.Clock.Set(MorningEmailTests.At(18, 8, 0));
        var browser = family.Browser;
        var today = await browser.GetFromJsonAsync<JsonElement>("/api/today");
        var id = today.GetProperty("picks")[0].GetProperty("id").GetString()!.ToLowerInvariant();
        var path = "/api/personalisation/events/" + id[..Verification.ShortId];
        using var visitor = family.Site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(path)).StatusCode);

        async Task<JsonElement[]> Read(bool hidden = false)
        {
            using var response = await browser.GetAsync(path);
            response.EnsureSuccessStatusCode();
            Assert.True(response.Headers.CacheControl?.Private);
            Assert.True(response.Headers.CacheControl?.NoStore);
            var page = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(hidden, page.GetProperty("hidden").GetBoolean());
            Assert.Equal(id, page.GetProperty("event").GetProperty("id").GetString());
            return [.. page.GetProperty("related").EnumerateArray()];
        }

        var hide = "/api/personalisation/not-interested";
        (await browser.PostAsJsonAsync(hide, new { eventId = id.ToUpperInvariant() })).EnsureSuccessStatusCode();
        await Read(hidden: true);
        (await browser.PostAsJsonAsync(hide, new { eventId = id })).EnsureSuccessStatusCode();
        var personal = await browser.GetFromJsonAsync<JsonElement>("/api/personalisation");
        Assert.Single(personal.GetProperty("hidden").EnumerateArray());
        (await browser.DeleteAsync("/api/personalisation/hidden/" + id)).EnsureSuccessStatusCode();
        var row = await Read();
        Assert.Equal(3, row.Length);
        var first = row.First().GetProperty("id").GetString();
        Assert.NotEqual(id, first);
        (await browser.PostAsJsonAsync("/api/personalisation/not-interested", new { eventId = first })).EnsureSuccessStatusCode();
        row = await Read();
        Assert.Equal(3, row.Length);
        Assert.DoesNotContain(row, card => card.GetProperty("id").GetString() == first);
        (await browser.PutAsJsonAsync("/api/personalisation", new { mode = "only", only = new[] { "films" } })).EnsureSuccessStatusCode();
        Assert.Empty(await Read());
    }
}
