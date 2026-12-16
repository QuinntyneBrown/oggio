// Acceptance Test
// Traces to: L2-006, L2-011, L2-023, L2-035, L2-041, L2-044, L2-049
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
        var answers = new Dictionary<string, object>
        {
            ["name"] = new[] { "Ada" },
            ["home"] = new[] { "Me and my kids" },
            ["child1-name"] = new[] { "Mia" },
            ["child1-age"] = new[] { "6" },
            ["child1-interests"] = new[] { "Swimming" },
            ["child1-more"] = new[] { "Yes" },
            ["child2-name"] = new[] { "Leo" },
            ["child2-age"] = new[] { "4" },
            ["child2-interests"] = new[] { "Live music" },
            ["child2-more"] = new[] { "No" },
            ["faith"] = Array.Empty<string>(),
            ["location"] = new[] { "Toronto" },
            ["driving"] = new { cars = 1, minutes = 30 },
            ["commitments"] = Array.Empty<string>()
        };
        foreach (var (key, values) in answers)
        {
            Assert.Equal(key, state!.Next);
            if (key == "driving")
            {
                foreach (var invalid in new object[] { 0, 3, 17, 65, "30 minutes" })
                {
                    var rejected = await browser.PutAsJsonAsync("/api/steps/driving", new { cars = 1, minutes = invalid });
                    Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
                    Assert.Contains("Choose an option.", await rejected.Content.ReadAsStringAsync());
                }
            }
            if (key == "commitments") Assert.Equal(HttpStatusCode.BadRequest, (await browser.GetAsync("/api/today")).StatusCode);
            var save = await browser.PutAsJsonAsync("/api/steps/" + key, values);
            state = await save.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Journey>();
        }
        Assert.Null(state!.Next);
        await CheckSwim(true, null);

        // Swimming ends at noon. Returning at 12:04 leaves four minutes to reach Leo's lesson.
        var lesson = new { name = "Piano", day = "Saturday", start = "12:08", end = "13:00", who = "Leo", where = "" };
        var created = await browser.PostAsJsonAsync("/api/commitments", lesson);
        var url = created.EnsureSuccessStatusCode().Headers.Location!;
        await CheckSwim(false);
        await ChangeLesson("Toronto", "12:08", true);
        await ChangeLesson("Studio Mouvement", "12:08", false);
        await ChangeLesson("Studio Mouvement", "12:19", true);
        await ChangeLesson("North York", "12:19", false);
        // The 34-minute trip to the lesson is independent of the 30-minute outing limit.
        await ChangeLesson("North York", "12:37", false);
        await ChangeLesson("North York", "12:38", true);
        await ChangeLesson("North York", "12:08", false);
        (await browser.PutAsJsonAsync(url, lesson with { start = "09:00", end = "10:00" })).EnsureSuccessStatusCode();
        var ahead = await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7");
        Assert.Equal("Piano", Assert.Single(ahead![0].Picks).AfterPlan);
        (await browser.DeleteAsync(url)).EnsureSuccessStatusCode();
        await CheckSwim(true, null);

        async Task ChangeLesson(string where, string start, bool fits)
        {
            (await browser.PutAsJsonAsync(url, lesson with { where = where, start = start })).EnsureSuccessStatusCode();
            await CheckSwim(fits);
        }

        async Task CheckSwim(bool fits, string? label = "Leo’s Piano")
        {
            var today = await browser.GetFromJsonAsync<OutingDay>("/api/today");
            var week = await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=7");
            var month = await browser.GetFromJsonAsync<OutingDay[]>("/api/forecast?days=30");
            Assert.Equal(7, week!.Length);
            Assert.Equal(30, month!.Length);
            Assert.Equal(today!.Date.AddDays(7), month[7].Date);
            foreach (var day in new[] { today, week[0], month[7] })
            {
                Assert.Equal(1, day.CheckedCount);
                Assert.Equal(label, day.PlanLabel);
                if (!fits) Assert.Empty(day.Picks);
                else
                {
                    var pick = Assert.Single(day.Picks);
                    Assert.Equal(4, pick.Minutes);
                    Assert.Contains("Mia", pick.Reason);
                }
            }
        }
    }
}
