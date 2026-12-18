// Acceptance Test
// Traces to: L2-141, L2-142, L2-144, L2-150, L2-244, L2-245, L2-246
// Description: Preview unsaved admin carousels with published events and a fictional family only.
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Tests;

public class CarouselPreviewTests
{
    private const string Endpoint = "/api/admin/carousels/preview";
    private sealed record Card(string Id, string Title, string Venue, string Cost, int? Score);
    private sealed record Preview(string Title, string Note, string Coverage, Card[] Events);

    private static async Task<Preview> See(HttpClient client, string kind, string? rule = null,
        string? signal = null, string title = "", string note = "", string[]? eventIds = null)
    {
        using var result = await client.PostAsJsonAsync(Endpoint, new
        {
            kind, size = "standard", title, note, rule, signal, eventIds = eventIds ?? [],
            showFrom = (string?)null, showUntil = (string?)null, version = 0
        });
        result.EnsureSuccessStatusCode();
        Assert.True(result.Headers.CacheControl?.NoStore);
        return (await result.Content.ReadFromJsonAsync<Preview>())!;
    }

    [Fact]
    public async Task HandPickedPreviewAllowsAnUnfinishedDraftAndKeepsAllSelectedEventsInOrder()
    {
        await using var site = new AdminApiTests.Site();
        using var client = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Endpoint, new { })).StatusCode);
        await site.SignIn(client, "owner@example.org");
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("https://oggio.ca" + Endpoint, new { })).StatusCode);
        var empty = await See(client, "editorial");
        Assert.Equal("Untitled carousel", empty.Title);
        Assert.Empty(empty.Events);
        var events = await client.GetFromJsonAsync<Api.EventList>("/api/admin/events");
        var swim = Assert.Single(events!.Events, e => e.Title == "Swimming");
        var ids = new[] { "charlie-brown-christmas", swim.Id };
        var preview = await See(client, "editorial", title: "Winter", note: "School break", eventIds: ids);
        Assert.Equal("Winter", preview.Title);
        Assert.Equal("School break", preview.Note);
        Assert.Equal(ids, preview.Events.Select(e => e.Id));
        Assert.Equal("Pool", preview.Events[1].Venue);
        Assert.Equal("Free", preview.Events[1].Cost);
        Assert.Null(preview.Events[1].Score);
        Assert.Empty((await client.GetFromJsonAsync<Api.CarouselList>("/api/admin/carousels"))!.Rows);
    }

    // Monday at 16:30 in Toronto by default. The bundled concert has ended.
    private static async Task<HttpClient> Editor(AdminApiTests.Site site, int daysAhead = 3)
    {
        site.Clock.Advance(TimeSpan.FromDays(daysAhead));
        var now = site.Clock.GetUtcNow();
        Listing Row(string title, int days, int hour, int minute = 0)
        {
            var start = now.AddDays(days).AddHours(hour - 16).AddMinutes(minute - 30);
            return new(title, start, start.AddHours(1), "Hall", 43.65, -79.38, "https://example.org",
                0, 0, 120, [], now, Sources: 2);
        }
        var inventory = new FakeListings(
            Row("Fossil dig", 1, 11, 59) with { Interests = ["Dinosaurs"] },
            Row("Christmas jazz", 2, 12) with { Interests = ["Live music"], Price = 5 },
            Row("Far away", 3, 16, 59) with { Latitude = 45 },
            Row("Adult show", 4, 17) with { MinAge = 16, Price = 15 },
            Row("Story time", 5, 20) with { Price = 3 },
            // End before the sample family's Sunday commitment, including the return trip.
            Row("Sunday walk", 6, 7),
            Row("Too late", 8, 9),
            Row("Draft", 2, 10) with { VerifiedAt = null });
        var host = site.WithWebHostBuilder(b => b.UseSetting("Carousels:ApplyVisibilityRules", "true").ConfigureServices(s => s.AddSingleton<IListings>(inventory)));
        var client = host.CreateClient(new() { BaseAddress = new Uri("https://admin.oggio.ca"), AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Oggio-Admin", "1");
        await site.SignIn(client, "owner@example.org");
        return client;
    }

    [Fact]
    public async Task AutomaticRulesUseTorontoStartsDistanceAndTheNextSevenDays()
    {
        await using var site = new AdminApiTests.Site();
        using var client = await Editor(site);
        async Task Check(string rule, params string[] titles)
        {
            var preview = await See(client, "automatic", rule: rule);
            Assert.Equal(titles, preview.Events.Select(e => e.Title));
            Assert.Contains(titles.Length.ToString(), preview.Coverage);
        }
        await Check("thisMorning", "Fossil dig", "Sunday walk");
        await Check("thisAfternoon", "Christmas jazz", "Far away");
        await Check("thisEvening", "Adult show", "Story time");
        await Check("free", "Fossil dig", "Sunday walk", "Far away");
        await Check("closeToHome", "Fossil dig", "Christmas jazz", "Adult show", "Story time", "Sunday walk");
        await Check("thisWeekend", "Sunday walk", "Story time");
        // These listings have no score, and none was found by a later read.
        await Check("newOnOggio");
        var favourites = await See(client, "automatic", rule: "familyFavourites");
        Assert.Empty(favourites.Events);
        Assert.Contains("Oggio score", favourites.Coverage);
    }

    [Theory]
    [InlineData(8, "Fossil dig")] // Saturday shows Sunday only.
    [InlineData(9, null)] // Sunday does not jump to next weekend.
    public async Task WeekendEndsOnTheComingSunday(int days, string? expected)
    {
        await using var site = new AdminApiTests.Site();
        using var client = await Editor(site, days);
        var weekend = await See(client, "automatic", rule: "thisWeekend");
        if (expected == null) Assert.Empty(weekend.Events);
        else Assert.Equal(expected, Assert.Single(weekend.Events).Title);
    }

    [Fact]
    public async Task NoSampleMatchesExplainsTheEmptyPreviewWithoutInventingCards()
    {
        await using var site = new AdminApiTests.Site(extend: b => b.UseSetting("Carousels:ApplyVisibilityRules", "true"));
        using var client = site.Browser();
        await site.SignIn(client, "owner@example.org");
        var preview = await See(client, "personal", signal: "personInterest", title: "Because {name} loves {interest}");
        Assert.Empty(preview.Events);
        Assert.Contains("No events match the sample family this week.", preview.Coverage);
    }

    [Fact]
    public async Task PersonalPreviewsUseOnlySampleAnswersSavedEventAndSitterDate()
    {
        await using var site = new AdminApiTests.Site();
        using var client = await Editor(site);
        async Task<Preview> Sample(string signal, string title, string note = "")
        {
            var preview = await See(client, "personal", signal: signal, title: title, note: note);
            Assert.Contains("Sample family", preview.Coverage);
            return preview;
        }
        var interest = await Sample("personInterest", "Because {name} loves {interest}");
        Assert.Equal("Because Leo loves dinosaurs", interest.Title);
        Assert.Equal("Fossil dig", Assert.Single(interest.Events).Title);
        var children = await Sample("childrenTogether", "For {children}", "Ages {ages}");
        Assert.Equal("For Leo and Ada", children.Title);
        Assert.Equal("Ages 8 and 5", children.Note);
        Assert.DoesNotContain(children.Events, e => e.Title == "Adult show");
        var faith = await Sample("faith", "Because you’re {faith}");
        Assert.Equal("Because you’re Christian", faith.Title);
        Assert.Equal("Christmas jazz", Assert.Single(faith.Events).Title);
        var fits = await Sample("goodFits", "Fits");
        Assert.Equal("Fossil dig", fits.Events[0].Title);
        Assert.DoesNotContain(fits.Events, e => e.Title is "Far away" or "Too late" or "Draft" or "Adult show");
        var saved = await Sample("somethingYouSaved", "Because you saved {saved}");
        Assert.Equal("Because you saved Family jazz hour", saved.Title);
        Assert.Equal("Christmas jazz", Assert.Single(saved.Events).Title);
        var adults = await Sample("aNightOut", "Just the two of you", "Sitter {when}");
        Assert.Equal("Sitter last Friday", adults.Note);
        Assert.Equal("Adult show", Assert.Single(adults.Events).Title);
    }
}
