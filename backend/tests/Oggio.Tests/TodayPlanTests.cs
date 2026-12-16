// Acceptance Test
// Traces to: L2-032, L2-044, L2-047, L2-049, L2-240, L2-241, L2-243
// Description: Either pick can reserve today without blocking itself or changing the forecast.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class TodayPlanTests
{
    private const string Plans = "/api/today/plans";
    private static readonly DateTimeOffset Now = new(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);
    private static Listing Show(string title, double hours) => new(title, Now.AddHours(hours),
        Now.AddHours(hours + 1), "Hall", 43.65, -79.38, "https://example.org", 0, 4, 9, [], Now);

    private static async Task<string> Ready(FamilyHost host, HttpClient client)
    {
        (await client.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        var id = host.Store.Families.Single(k => k.Value.Home == null).Key;
        host.Store.Families[id] = new(new() { ["travel"] = ["30"], ["child1-age"] = ["5"] },
            new(43.65, -79.38, "America/Toronto"));
        return id;
    }

    private static async Task<JsonElement[]> Picks(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/today")).GetProperty("picks").EnumerateArray().ToArray();

    [Fact]
    public async Task SecondPickReplacesOnlyItsClashesAndIsPrivateAndReversible()
    {
        await using var host = new FamilyHost(new FakeListings(Show("Music", 3), Show("Dance", 3.5), Show("Games", 6)));
        using var browser = host.Browser();
        await Ready(host, browser);
        var before = await Picks(browser);
        Assert.Equal(["Music", "Dance"], before.Select(p => p.GetProperty("title").GetString()));
        Assert.Equal("Ages 4–9", before[0].GetProperty("ages").GetString());
        var add = new { eventId = before[1].GetProperty("id").GetString() };
        var created = await browser.PostAsJsonAsync(Plans, add);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var plan = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = plan.GetProperty("id").GetGuid();
        Assert.Equal("2026-07-11", plan.GetProperty("date").GetString());
        var again = await browser.PostAsJsonAsync(Plans, add);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(id, (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());
        var clash = await browser.PostAsJsonAsync(Plans, new { eventId = before[0].GetProperty("id") });
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
        Assert.Equal("Dance", (await clash.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("clashesWith").GetProperty("title").GetString());
        var after = await Picks(browser);
        Assert.Equal(["Dance", "Games"], after.Select(p => p.GetProperty("title").GetString()));
        Assert.True(after[0].GetProperty("inTodaysPlans").GetBoolean());
        Assert.Equal(id, after[0].GetProperty("todayPlanId").GetGuid());
        Assert.False(after[1].GetProperty("inTodaysPlans").GetBoolean());
        var forecast = await browser.GetFromJsonAsync<JsonElement[]>("/api/forecast?days=7");
        Assert.Equal("Music", forecast![0].GetProperty("picks")[0].GetProperty("title").GetString());
        using var other = host.Browser();
        await Ready(host, other);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"{Plans}/{id}")).StatusCode);
        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync($"{Plans}/{id}")).StatusCode);
        Assert.Equal("Music", (await Picks(browser))[0].GetProperty("title").GetString());
    }

    [Fact]
    public void WeekendAndSitterUseEachLocalDayButOnlySitterIgnoresChildRestrictions()
    {
        var family = new Household(new() { ["travel"] = ["30"], ["child1-age"] = ["5"] },
            new(43, -79, "America/Toronto"))
        {
            Plans = [new(Guid.NewGuid(), "Piano", "Sunday", "12:00", "13:00")],
        };
        var sunday = Show("Sunday", 26);
        var adult = Show("Evening", 10) with { MinAge = 18, ChildRequired = true };
        Candidate[] events = [new(sunday, 10), new(Show("Overlaps piano", 28), 10),
            new(adult, 10), new(adult with { Title = "Too far" }, 31),
            new(adult with { Title = "Stale", VerifiedAt = null }, 10)];
        var weekend = Ranking.ForCarousel(family, Now, events, null, null, sitter: false);
        Assert.Equal("Sunday", Assert.Single(weekend).Event.Title);
        var sitter = Ranking.ForCarousel(family, Now, events, null, null, sitter: true);
        Assert.Equal(["Evening", "Sunday"], sitter.Select(x => x.Event.Title));
        family.Answers.Remove("child1-age");
        Assert.Single(Ranking.ForCarousel(family, Now, [new(adult, 10)], null, null, sitter: true));
        Assert.Empty(Ranking.ForCarousel(family, Now, [new(adult, 10)], null, null, sitter: false));
    }

    [Fact]
    public void APlanBlocksTravelAndBufferOnlyOnItsOwnDateAndNeverBlocksItself()
    {
        var date = new DateOnly(2026, 7, 11);
        var show = Show("Music", 3);
        var plan = new TodayPlan(Guid.NewGuid(), show.Title, show.Venue, date, show.Start, show.End,
            TodayPlan.EventIdOf(show), show.Url, 15);
        var family = new Household(new() { ["travel"] = ["30"] }, new(43, -79, "America/Toronto"))
        {
            TodayPlans = [plan],
        };
        Candidate[] events = [new(show, 10), new(Show("Dance", 3.5), 10), new(Show("Buffer", 4.25), 10),
            new(Show("Later", 5), 10), new(Show("Tomorrow", 27.5), 10)];
        foreach (var sitter in new[] { false, true })
            Assert.Equal(["Music", "Later", "Tomorrow"],
                Ranking.ForCarousel(family, Now, events, null, null, sitter).Select(x => x.Event.Title));
    }

    [Fact]
    public async Task UnknownEndReservesAnHourAndExpiresAtHomeMidnight()
    {
        await using var host = new FamilyHost(new FakeListings(Show("Play", 3) with { UnknownEnd = true, End = Now.AddHours(15) }));
        using var browser = host.Browser();
        var id = await Ready(host, browser);
        var pick = Assert.Single(await Picks(browser));
        var add = new { eventId = pick.GetProperty("id") };
        var result = await browser.PostAsJsonAsync(Plans, add);
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        Assert.Equal(Now.AddHours(4), (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("end").GetDateTimeOffset());

        await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite("Data Source=:memory:").Options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        var store = new Households(db);
        var family = host.Store.Families[id];
        await store.Save(id, family, default);
        db.ChangeTracker.Clear();
        var midnight = Now.AddHours(16);
        Assert.Empty(family.TodayPlansOn(new DateOnly(2026, 7, 12)));
        Assert.Equal(0, await store.ExpirePlans(midnight.AddSeconds(-1), default));
        Assert.Equal(1, await store.ExpirePlans(midnight, default));
        db.ChangeTracker.Clear();
        var saved = await store.Find(id, default);
        Assert.Empty(saved!.TodayPlans);
        Assert.Equal("5", saved.Answer("child1-age"));
    }

    [Fact]
    public async Task RechecksWeeklyPlansAndRejectsExtraOrCrossSiteFields()
    {
        await using var host = new FamilyHost(new FakeListings(Show("Play", 3)));
        using var browser = host.Browser();
        var id = await Ready(host, browser);
        var eventId = Assert.Single(await Picks(browser)).GetProperty("id");
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync(Plans, new { eventId, title = "Spoof" })).StatusCode);
        var family = host.Store.Families[id];
        host.Store.Families[id] = family with { Plans = [new(Guid.NewGuid(), "Lunch", "Saturday", "12:10", "13:00")] };
        Assert.Equal(HttpStatusCode.Conflict, (await browser.PostAsJsonAsync(Plans, new { eventId })).StatusCode);
        browser.DefaultRequestHeaders.Add("Origin", "https://example.org");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsJsonAsync(Plans, new { eventId })).StatusCode);
        Assert.Empty(host.Store.Families[id].TodayPlans);
    }

    [Fact]
    public async Task RemovedListingsAreGoneAndAFullDayStillReportsTheRealCount()
    {
        var data = new[] { Show("Music", 3), Show("Dance", 3.5) };
        await using var host = new FamilyHost(new FakeListings(data));
        using var browser = host.Browser();
        await Ready(host, browser);
        var before = await Picks(browser);
        var first = new { eventId = before[0].GetProperty("id") };
        var second = new { eventId = before[1].GetProperty("id") };
        (await browser.PostAsJsonAsync(Plans, first)).EnsureSuccessStatusCode();
        data[0] = Show("Storytime", 3);
        var full = await browser.GetFromJsonAsync<JsonElement>("/api/today");
        Assert.Empty(full.GetProperty("picks").EnumerateArray());
        Assert.Equal(2, full.GetProperty("checkedCount").GetInt32());
        Assert.True(full.GetProperty("plansFilledDay").GetBoolean());
        data[1] = Show("Songs", 3.5);
        Assert.Equal(HttpStatusCode.Gone, (await browser.PostAsJsonAsync(Plans, second)).StatusCode);
    }

    [Fact]
    public async Task InvalidUnknownAndExpiredChoicesCannotCreatePlans()
    {
        await using var host = new FamilyHost(new FakeListings(Show("Music", 3)));
        using var browser = host.Browser();
        var unknown = new { eventId = "unknown" };
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PostAsJsonAsync(Plans, unknown)).StatusCode);
        await Ready(host, browser);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.PostAsJsonAsync(Plans, unknown)).StatusCode);
        foreach (var eventId in new[] { "", new string('x', 81) })
            Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync(Plans, new { eventId })).StatusCode);
        var pick = Assert.Single(await Picks(browser));
        ((Clock)host.Services.GetRequiredService<TimeProvider>()).Advance(TimeSpan.FromHours(4));
        Assert.Equal(HttpStatusCode.Gone, (await browser.PostAsJsonAsync(Plans,
            new { eventId = pick.GetProperty("id") })).StatusCode);
    }
}
