// Acceptance Test
// Traces to: L2-048
// Description: Today and Ahead explain the same pick and the explanation changes with weekly plans.
using System.Net.Http.Json;
using System.Text.Json;
using Oggio.Application.Commitments;
namespace Oggio.Tests;

public class ReasonApiTests
{
    [Fact]
    public async Task TodayAndAheadExplainTheSamePickAsWeeklyPlansChange()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        var id = Assert.Single(host.Store.Families).Key;
        host.Store.Families[id] = new(new()
        {
            ["child1-name"] = ["Leo"],
            ["child1-interests"] = ["Swimming"],
            ["cars"] = ["One"],
            ["travel"] = ["30"]
        }, new(43.65, -79.38, "America/Toronto"));

        // The swim starts at 11:00 in Toronto. Both plans qualify, but only the latest is named.
        var choir = await browser.PostAsJsonAsync("/api/commitments", new PlanInput("Choir", "Saturday", "08:00", "09:00"));
        var choirUrl = choir.EnsureSuccessStatusCode().Headers.Location!;
        var lesson = new PlanInput("Ballet", "Saturday", "09:30", "10:00", "Leo");
        var ballet = await browser.PostAsJsonAsync("/api/commitments", lesson);
        var balletUrl = ballet.EnsureSuccessStatusCode().Headers.Location!;
        await CheckReason(" It starts after Leo's Ballet.", "Ballet");

        (await browser.PutAsJsonAsync(balletUrl, lesson with { Name = "Piano", Who = "Everyone" })).EnsureSuccessStatusCode();
        await CheckReason(" It starts after Piano.", "Piano");
        (await browser.DeleteAsync(balletUrl)).EnsureSuccessStatusCode();
        await CheckReason(" It starts after Choir.", "Choir");
        (await browser.DeleteAsync(choirUrl)).EnsureSuccessStatusCode();
        await CheckReason("", null);

        async Task CheckReason(string suffix, string? afterPlan)
        {
            var today = await browser.GetFromJsonAsync<JsonElement>("/api/today");
            var week = await browser.GetFromJsonAsync<JsonElement>("/api/forecast?days=7");
            var month = await browser.GetFromJsonAsync<JsonElement>("/api/forecast?days=30");
            foreach (var day in new[] { today, week[0], month[7] })
            {
                var pick = Assert.Single(day.GetProperty("picks").EnumerateArray());
                Assert.Equal("Leo loves swimming, a 4-minute drive away." + suffix, pick.GetProperty("reason").GetString());
                Assert.Equal(afterPlan, pick.TryGetProperty("afterPlan", out var tag) ? tag.GetString() : null);
            }
        }
    }
}
