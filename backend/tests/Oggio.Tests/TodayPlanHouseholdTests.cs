// Acceptance Test
// Traces to: L2-240, L2-241, L2-243
// Description: A one-off plan belongs to the household whether or not it is signed in, is erased with it, logs no title and clears overlapping carousel events.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Oggio.Application;
using Oggio.Domain;

namespace Oggio.Tests;

public class TodayPlanHouseholdTests
{
    private const string Plans = "/api/today/plans";
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 14, 0, 0, TimeSpan.Zero);
    private static readonly GooglePerson Maya = new("subject-maya", "maya@example.org");

    private static Listing Event(string title, double hours) => new(title, Now.AddHours(hours),
        Now.AddHours(hours + 1), title + " hall", 43.65, -79.38,
        "https://example.org/" + Uri.EscapeDataString(title), 0, 0, 120, ["Swimming"], Now);

    private static async Task<HttpClient> Ready(HttpClient browser)
    {
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        foreach (var (step, body) in new (string, object)[]
        {
            ("about", new { name = "Maya", home = "solo" }), ("faith", new { faith = (string?)null }),
            ("location", new { place = "Toronto" }), ("driving", new { cars = 1, minutes = 30 }),
            ("commitments", new { })
        })
            (await browser.PutAsJsonAsync("/api/steps/" + step, body)).EnsureSuccessStatusCode();
        return browser;
    }

    private static async Task<JsonElement[]> Picks(HttpClient browser) =>
        [.. (await browser.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("picks").EnumerateArray()];

    [Fact]
    public async Task SignedInAndAnonymousHouseholdsKeepTheirOwnPlansAndLogNoTitle()
    {
        var log = new LoggingTests.Capture();
        await using var site = new AccountSite(log: log)
        {
            Configure = services => services.AddSingleton<IListings>(
                new FakeListings(Event("Secret swim", 3), Event("Secret dance", 6)))
        };
        site.Clock.Set(Now);
        using var anonymous = await Ready(site.Browser());
        using var phone = site.Browser();
        await site.SignIn(phone, Maya, "sign-up");
        await Ready(phone);
        using var laptop = site.Browser();
        await site.SignIn(laptop, Maya);

        var pick = (await Picks(anonymous))[0].GetProperty("id").GetString();
        var own = await anonymous.PostAsJsonAsync(Plans, new { eventId = pick });
        Assert.Equal(HttpStatusCode.Created, own.StatusCode);
        var anonymousPlan = (await own.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        // Nothing has moved to the account.
        Assert.Empty((await phone.GetFromJsonAsync<JsonElement[]>(Plans))!);
        var added = await phone.PostAsJsonAsync(Plans, new { eventId = pick });
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var id = (await added.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        // The other signed-in browser sees the same plan, and a repeat makes no second one.
        Assert.Equal(HttpStatusCode.OK, (await laptop.PostAsJsonAsync(Plans, new { eventId = pick })).StatusCode);
        Assert.Equal(id, (await Picks(laptop))[0].GetProperty("todayPlanId").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, (await laptop.DeleteAsync($"{Plans}/{anonymousPlan}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.DeleteAsync($"{Plans}/{id}")).StatusCode);

        // Adding the second pick leaves both on screen, both marked.
        var second = (await Picks(phone))[1].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Created, (await phone.PostAsJsonAsync(Plans, new { eventId = second })).StatusCode);
        var both = await Picks(laptop);
        Assert.Equal(2, both.Length);
        Assert.All(both, item => Assert.True(item.GetProperty("inTodaysPlans").GetBoolean()));

        Assert.Equal(HttpStatusCode.NoContent, (await laptop.DeleteAsync($"{Plans}/{id}")).StatusCode);
        Assert.Single((await phone.GetFromJsonAsync<JsonElement[]>(Plans))!);
        Assert.DoesNotContain("Secret", string.Join('\n', log.Records));
    }

    [Fact]
    public async Task ErasingTheHouseholdTakesItsTodayPlansWithIt()
    {
        await using var site = new AccountSite
        {
            Configure = services => services.AddSingleton<IListings>(new FakeListings(Event("Secret swim", 3)))
        };
        site.Clock.Set(Now);
        using var browser = await Ready(site.Browser());
        var pick = (await Picks(browser))[0].GetProperty("id").GetString();
        (await browser.PostAsJsonAsync(Plans, new { eventId = pick })).EnsureSuccessStatusCode();
        await using var db = site.Database();
        Assert.Contains("Secret swim", (await db.Families.AsNoTracking().SingleAsync()).Data);

        (await browser.DeleteAsync("/api/household")).EnsureSuccessStatusCode();
        Assert.Empty(await db.Families.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task DeletingTheAccountTakesItsTodayPlansAndNoOneElses()
    {
        await using var site = new AccountSite
        {
            Configure = services => services.AddSingleton<IListings>(new FakeListings(Event("Secret swim", 3)))
        };
        site.Clock.Set(Now);
        using var anonymous = await Ready(site.Browser());
        using var signedIn = site.Browser();
        await site.SignIn(signedIn, Maya, "sign-up");
        await Ready(signedIn);
        foreach (var browser in new[] { anonymous, signedIn })
        {
            var pick = (await Picks(browser))[0].GetProperty("id").GetString();
            (await browser.PostAsJsonAsync(Plans, new { eventId = pick })).EnsureSuccessStatusCode();
        }

        var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/account");
        delete.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        (await signedIn.SendAsync(delete)).EnsureSuccessStatusCode();

        await using var db = site.Database();
        Assert.Contains("Secret swim", (await db.Families.AsNoTracking().SingleAsync()).Data);
        Assert.Single((await anonymous.GetFromJsonAsync<JsonElement[]>(Plans))!);
    }

    [Fact]
    public async Task CarouselsLeaveOutEventsThatOverlapATodayPlan()
    {
        const string admin = "https://admin.oggio.ca/api/admin/carousels";
        // Two picks, then one event overlapping the second and three clear of both.
        Listing[] events = [Event("Pick one", 3), Event("Pick two", 6), Event("Overlaps", 6.5),
            Event("Clear one", 9), Event("Clear two", 11), Event("Clear three", 13)];
        await using var site = new AdminApiTests.Site(extend: builder => builder.UseSetting("Carousels:ApplyVisibilityRules", "true").ConfigureServices(services =>
            services.AddSingleton<IListings>(new FakeListings(events))));
        site.Clock.Set(Now);
        using var team = site.Browser();
        await site.SignIn(team, "owner@example.org");
        var draft = new { kind = "automatic", size = "standard", title = "Free today", note = "", rule = "free",
            eventIds = Array.Empty<string>(), version = 0 };
        var created = await (await team.PostAsJsonAsync(admin, draft)).Content.ReadFromJsonAsync<JsonElement>();
        var version = (await team.GetFromJsonAsync<JsonElement>(admin)).GetProperty("version").GetInt32();
        (await team.PostAsJsonAsync($"{admin}/{created.GetProperty("id").GetString()}/publish", new { version }))
            .EnsureSuccessStatusCode();

        using var home = await Ready(site.CreateClient(new() { BaseAddress = new Uri("https://oggio.ca") }));
        async Task<string[]> Row() => [.. (await home.GetFromJsonAsync<JsonElement>("/api/today/carousels"))
            .GetProperty("carousels").EnumerateArray()
            .SelectMany(row => row.GetProperty("events").EnumerateArray())
            .Select(e => e.GetProperty("title").GetString()!)];

        var picks = await Picks(home);
        Assert.Contains("Overlaps", await Row());
        var first = picks.Single(p => p.GetProperty("title").GetString() == "Pick two").GetProperty("id").GetString();
        (await home.PostAsJsonAsync(Plans, new { eventId = first })).EnsureSuccessStatusCode();

        var after = await Row();
        Assert.DoesNotContain("Overlaps", after);
        Assert.DoesNotContain("Pick two", after);
        Assert.Contains("Clear one", after);
    }
}
