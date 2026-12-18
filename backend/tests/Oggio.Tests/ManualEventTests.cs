// Acceptance Test
// Traces to: L2-369
// Description: Drafts and their uploads stay private until an editor publishes a weekly event.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;
using Oggio.Infrastructure.Transfer;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ManualEventTests
{
    [Fact]
    public async Task DraftGalleryBecomesPublicOnce()
    {
        await using var site = new AdminApiTests.Site(extend: b => b.ConfigureServices(s =>
            s.AddScoped<Application.IListings, FeedStore>()));
        using var admin = site.Browser();
        using var visitor = site.CreateClient();
        var url = "/api/admin/manual-events/" + Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync(url)).StatusCode);
        await site.SignIn(admin, AdminApiTests.Owner);
        var fields = new
        {
            title = "Family swim", activity = "Swimming", organiser = "City", summary = "Try the slides",
            date = "2026-12-20", start = "11:00", end = "12:00", until = "2026-12-27", weekly = true,
            venue = "Pool", area = "Toronto", minAge = 0, maxAge = 12, price = 0, booking = "https://example.org/swim"
        };
        (await admin.PutAsJsonAsync(url, new { fields })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(url + "?publish=true", new { fields })).StatusCode);
        using var file = AdminApiTests.Form(AdminApiTests.Picture(1600, 900));
        var uploaded = (await admin.PostAsync(url + "/images", file)).EnsureSuccessStatusCode();
        var image = (await uploaded.Content.ReadFromJsonAsync<EventImage>())!;
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(image.Src)).StatusCode);
        Assert.False((await visitor.GetAsync(image.Src)).IsSuccessStatusCode);
        var request = new { fields, photos = new[] { new { image.Id, alt = "Pool slide" } }, coverId = image.Id };
        (await admin.PutAsJsonAsync(url, request)).EnsureSuccessStatusCode();
        Assert.Contains("Pool slide", await admin.GetStringAsync(url));
        Assert.DoesNotContain("Family swim", await admin.GetStringAsync("/api/admin/events"));
        var publish = url + "?publish=true";
        var receipt = (await admin.PutAsJsonAsync(publish, request)).EnsureSuccessStatusCode();
        var body = await receipt.Content.ReadAsStringAsync();
        Assert.Contains("/e/", body);
        Assert.Equal(body, await (await admin.PutAsJsonAsync(publish, request)).Content.ReadAsStringAsync());
        // A later transfer writes the same operator source. Force a fresh read of both sets of listings.
        await using (var scope = site.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            var now = site.Clock.GetUtcNow();
            var imported = new Listing("Imported swim", now.AddDays(1), now.AddDays(1).AddHours(1), "Pool",
                43.65, -79.38, "https://example.org/import", 0, 0, 12, ["Swimming"], now);
            db.Feeds.Add(new() { Id = Verification.AdminSource, Data = "null", Imported = JsonSerializer.Serialize(
                new[] { new ImportedBlock(Verification.AdminSource, now, null, [imported]) }) });
            await db.SaveChangesAsync();
            scope.ServiceProvider.GetRequiredService<PublicEventIndex>().Invalidate();
        }
        Assert.Contains("Imported swim", await admin.GetStringAsync("/api/admin/events"));
        var events = (await admin.GetFromJsonAsync<JsonElement>("/api/admin/events")).GetProperty("events")
            .EnumerateArray().Where(e => e.GetProperty("title").GetString() == fields.title).ToArray();
        Assert.Equal(2, events.Length);
        foreach (var item in events)
        {
            var path = "/api/events/" + item.GetProperty("id").GetString()![..16];
            var page = await visitor.GetStringAsync(path);
            Assert.Contains("Pool slide", page);
            Assert.Contains(fields.summary, page);
            Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(path + "/photos/" + image.Id)).StatusCode);
        }

        site.Clock.Advance(TimeSpan.FromDays(3));
        using var returning = site.Browser();
        await site.SignIn(returning, AdminApiTests.Owner);
        var later = await returning.GetFromJsonAsync<JsonElement>("/api/admin/events");
        Assert.Contains(later.GetProperty("events").EnumerateArray(), e =>
            e.GetProperty("title").GetString() == fields.title && e.GetProperty("published").GetBoolean());
    }
}
