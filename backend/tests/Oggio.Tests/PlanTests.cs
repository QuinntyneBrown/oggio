// Acceptance Test
// Traces to: L2-025, L2-026, L2-031, L2-049
// Description: Validate and persist weekly plans, including the per-household limit.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
namespace Oggio.Tests;

public class PlanTests
{
    [Fact]
    public async Task AddsEditsAndRemovesWeeklyPlans()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        await browser.PostAsync("/api/household", null);
        const string url = "/api/commitments";
        var plan = new { name = "Swimming", day = "Saturday", start = "15:00", end = "16:00" };
        var created = await browser.PostAsJsonAsync(url, plan);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var plans = await browser.GetFromJsonAsync<JsonElement[]>(url);
        var first = Assert.Single(plans!);
        Assert.Equal("15:00", first.GetProperty("start").GetString());
        var item = url + "/" + first.GetProperty("id").GetGuid();
        Assert.Equal(item, created.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PutAsJsonAsync(item, plan with { end = "14:00" })).StatusCode);
        (await browser.PutAsJsonAsync(item, plan with { day = "Sunday" })).EnsureSuccessStatusCode();
        Assert.Equal("Sunday", (await browser.GetFromJsonAsync<JsonElement[]>(url))![0].GetProperty("day").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await browser.DeleteAsync(item)).StatusCode);
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement[]>(url))!);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.PutAsJsonAsync(item, plan)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.DeleteAsync(item)).StatusCode);
    }

    [Fact]
    public async Task RequiresAHouseholdForAllPlanOperations()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        const string url = "/api/commitments";
        var item = $"{url}/{Guid.NewGuid()}";
        var plan = new { name = "Ballet", day = "Tuesday", start = "10:00", end = "11:00" };
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PostAsJsonAsync(url, plan)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PutAsJsonAsync(item, plan)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.DeleteAsync(item)).StatusCode);
    }

    [Fact]
    public async Task RejectsInvalidPlansWithoutStoringThem()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        await browser.PostAsync("/api/household", null);
        const string url = "/api/commitments";
        var plan = new { name = "Swimming", day = "Saturday", start = "09:00", end = "10:00" };
        foreach (var invalid in new[] {
            plan with { name = " " }, plan with { name = new string('x', 61) },
            plan with { day = "7" }, plan with { start = "9:00" }, plan with { end = "24:00" },
            plan with { end = "09:00" }, plan with { end = "08:30" }
        })
        {
            var response = await browser.PostAsJsonAsync(url, invalid);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Enter an activity, weekday and an end time after the start.", body.GetProperty("detail").GetString());
        }
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement[]>(url))!);
    }

    [Fact]
    public async Task RejectsTheThirtyFirstPlanButAllowsChangesAtTheLimit()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        await browser.PostAsync("/api/household", null);
        const string url = "/api/commitments";
        var plan = new { name = "Swimming", day = "Saturday", start = "09:00", end = "10:00" };
        for (var i = 1; i <= 30; i++)
            (await browser.PostAsJsonAsync(url, plan with { name = $"Plan {i}" })).EnsureSuccessStatusCode();
        var response = await browser.PostAsJsonAsync(url, plan);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("You can keep up to 30 weekly plans.", body.GetProperty("detail").GetString());
        var plans = (await browser.GetFromJsonAsync<Oggio.Domain.Commitment[]>(url))!;
        Assert.Equal(30, plans.Length);
        var item = $"{url}/{plans[0].Id}";
        (await browser.PutAsJsonAsync(item, plan)).EnsureSuccessStatusCode();
        (await browser.DeleteAsync(item)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, (await browser.PostAsJsonAsync(url, plan)).StatusCode);
    }

    [Fact]
    public async Task KeepsOnlyValidAttendeesAndLocationsForScheduling()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        await browser.PostAsync("/api/household", null);
        (await browser.PutAsJsonAsync("/api/steps/about", new { name = "Maya", home = "solo" })).EnsureSuccessStatusCode();
        const string url = "/api/commitments";
        var plan = new { name = "Ballet", day = "Saturday", start = "09:00", end = "10:00", who = "Maya", where = "Ottawa" };
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync(url, plan with { who = "Unknown" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync(url, plan with { where = new string('X', 81) })).StatusCode);
        (await browser.PostAsJsonAsync(url, plan)).EnsureSuccessStatusCode();
        var saved = Assert.Single((await browser.GetFromJsonAsync<Oggio.Domain.Commitment[]>(url))!);
        Assert.Equal(plan.who, saved.Who);
        Assert.Equal(plan.where, saved.Where);
    }

    [Fact]
    public async Task RefusedUpdatesLeaveTheSavedPlanAtItsTrimmedLimits()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        await browser.PostAsync("/api/household", null);
        const string url = "/api/commitments";
        var activity = new string('a', 60);
        var where = new string('b', 80);
        var input = new { name = $" {activity} ", day = "Wednesday", start = "00:00", end = "23:59", who = "Everyone", where };
        var created = await browser.PostAsJsonAsync(url, input);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var saved = await created.Content.ReadFromJsonAsync<Oggio.Domain.Commitment>();
        Assert.Equal(activity, saved!.Name);
        Assert.Equal(where, saved.Where);
        foreach (var invalid in new[]
        {
            input with { name = $" {activity}x " },
            input with { day = "Thu" },
            input with { start = "07:00:00" },
            input with { end = "00:00" },
            input with { where = where + "x" },
            input with { who = "Stranger" }
        })
        {
            var update = await browser.PutAsJsonAsync(created.Headers.Location, invalid);
            Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
            var body = await update.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(invalid.who == "Everyone" ? "Enter an activity, weekday and an end time after the start."
                : "Choose a household member or Everyone.", body.GetProperty("detail").GetString());
        }
        Assert.Equal(saved, Assert.Single((await browser.GetFromJsonAsync<Oggio.Domain.Commitment[]>(url))!));
    }
}
