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
        created.EnsureSuccessStatusCode();
        var plans = await browser.GetFromJsonAsync<JsonElement[]>(url);
        var first = Assert.Single(plans!);
        Assert.Equal("15:00", first.GetProperty("start").GetString());
        var item = url + "/" + first.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PutAsJsonAsync(item, plan with { end = "14:00" })).StatusCode);
        (await browser.PutAsJsonAsync(item, plan with { day = "Sunday" })).EnsureSuccessStatusCode();
        Assert.Equal("Sunday", (await browser.GetFromJsonAsync<JsonElement[]>(url))![0].GetProperty("day").GetString());
        (await browser.DeleteAsync(item)).EnsureSuccessStatusCode();
        Assert.Empty((await browser.GetFromJsonAsync<JsonElement[]>(url))!);
    }
}
