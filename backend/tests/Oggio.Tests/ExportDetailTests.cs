// Acceptance Test
// Traces to: L2-212, L2-215
// Description: The file says when each weekly plan was added, and a request's time is given in the household's own zone.
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api.Accounts;
using Oggio.Api.Email;

namespace Oggio.Tests;

public sealed class ExportDetailTests
{
    private sealed class Sink : IMailSender
    {
        public Task Send(Mail mail, CancellationToken token) => Task.CompletedTask;
    }

    private static AccountSite Site() => new()
    {
        Settings = new()
        {
            ["Email:Delivery"] = "true", ["Export:Enabled"] = "true",
            ["Email:UnsubscribeKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
        },
        Configure = services => services.AddSingleton<IMailSender>(new Sink()),
    };

    private static async Task<HttpClient> Family(AccountSite site)
    {
        var browser = site.Browser();
        await site.SignIn(browser, new("detail-maya", "maya@example.test"), "sign-up");
        (await browser.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        foreach (var (key, answer) in new (string, object)[]
        {
            ("about", new { name = "Maya", home = "kids" }),
            ("children", new { children = new[] { new { name = "Ari", age = 7, interests = new[] { "Swimming" } } } }),
            ("faith", new { faith = (string?)null }),
            ("location", new { place = "Halifax" }), ("driving", new { cars = 1, minutes = 30 }),
        })
        {
            using var saved = await browser.PutAsJsonAsync("/api/steps/" + key, answer);
            Assert.True(saved.IsSuccessStatusCode, key + ": " + await saved.Content.ReadAsStringAsync());
        }
        return browser;
    }

    [Fact]
    public async Task AWeeklyPlanKeepsTheDayItWasAddedThroughAnEdit()
    {
        await using var site = Site();
        using var maya = await Family(site);
        var added = site.Clock.GetUtcNow();
        var body = new { name = "Swim", day = "Monday", start = "17:00", end = "18:00", who = "Everyone", where = "" };
        var plan = await (await maya.PostAsJsonAsync("/api/commitments", body)).Content.ReadFromJsonAsync<JsonElement>();
        // The browser's view of a plan is unchanged.
        Assert.False(plan.TryGetProperty("added", out _));
        site.Clock.Advance(TimeSpan.FromDays(2));
        (await maya.PutAsJsonAsync("/api/commitments/" + plan.GetProperty("id").GetString(), body)).EnsureSuccessStatusCode();

        Guid id;
        await using (var db = site.Database()) id = db.Accounts.Single().Id;
        await using var scope = site.Services.CreateAsyncScope();
        var (_, content) = await scope.ServiceProvider.GetRequiredService<ExportBuilder>().Build(id, added, default);
        var file = JsonDocument.Parse(content).RootElement;

        Assert.Equal(added, file.GetProperty("plans")[0].GetProperty("added").GetDateTimeOffset());
    }

    [Fact]
    public async Task TheRequestTimeCarriesTheHouseholdsOffset()
    {
        await using var site = Site();
        using var maya = await Family(site);

        var asked = await (await maya.PostAsync("/api/account/export", null)).Content.ReadFromJsonAsync<JsonElement>();
        var read = await maya.GetFromJsonAsync<JsonElement>("/api/account");

        // 14:00 UTC is 10:00 in Halifax in December, and not the default zone.
        foreach (var at in new[] { asked, read.GetProperty("export") })
            Assert.Equal("2026-12-18T10:00:00-04:00", at.GetProperty("requestedAt").GetString());
    }
}
