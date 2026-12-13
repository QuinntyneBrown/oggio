// Acceptance Test
// Traces to: L2-006, L2-011, L2-023, L2-035, L2-044
// Description: Save a travel limit and replan a completed household's day.
using Oggio.Domain;
using System.Net;
using System.Net.Http.Json;
namespace Oggio.Tests;

public class FamilyDayTests
{
    [Fact]
    public async Task TakesTheFamilyThroughSetupThenReplansAroundTheirLesson()
    {
        await using var host = new FamilyHost();
        using var browser = host.Browser();
        var state = await (await browser.PostAsync("/api/household", null)).Content.ReadFromJsonAsync<Journey>();
        var answers = new Dictionary<string, string[]>
        {
            ["name"] = ["Ada"],
            ["partner"] = ["On my own"],
            ["kids"] = ["Yes"],
            ["child1-name"] = ["Mia"],
            ["child1-age"] = ["6"],
            ["child1-interests"] = ["Swimming"],
            ["child1-more"] = ["No"],
            ["faith"] = [],
            ["location"] = ["Toronto"],
            ["cars"] = ["One"],
            ["travel"] = ["30"],
            ["commitments"] = []
        };
        foreach (var (key, values) in answers)
        {
            Assert.Equal(key, state!.Next);
            if (key == "travel")
            {
                foreach (var invalid in new[] { "0", "3", "17", "65", "30 minutes" })
                {
                    var rejected = await browser.PutAsJsonAsync("/api/steps/travel", new[] { invalid });
                    Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
                    Assert.Contains("Choose an option.", await rejected.Content.ReadAsStringAsync());
                }
            }
            if (key == "commitments") Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync("/api/today")).StatusCode);
            var save = await browser.PutAsJsonAsync("/api/steps/" + key, values);
            state = await save.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Journey>();
        }
        Assert.Null(state!.Next);
        var day = await browser.GetFromJsonAsync<OutingDay>("/api/today");
        Assert.Contains("Mia", Assert.Single(day!.Picks).Reason);
        var lesson = await browser.PostAsJsonAsync("/api/commitments", new { name = "Lesson", day = "Saturday", start = "12:05", end = "13:00" });
        lesson.EnsureSuccessStatusCode();
        var quiet = await browser.GetFromJsonAsync<OutingDay>("/api/today");
        Assert.Empty(quiet!.Picks);
        Assert.Equal(1, quiet.CheckedCount);
        Assert.Equal("Lesson", quiet.PlanLabel);
        var week = await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7");
        Assert.Equal(7, week!.Length);
        Assert.Empty(week[0].Picks);
    }
}
