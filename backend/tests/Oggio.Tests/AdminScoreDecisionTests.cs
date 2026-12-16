// Acceptance Test
// Traces to: L2-130, L2-131, L2-132
// Description: Admins override, revert and accept scores; the first of two decisions stands and history keeps them all.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Domain;
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

public class AdminScoreDecisionTests
{
    private const string Events = "/api/admin/events";
    private const string Reason = "We visited the new venue in May.";

    [Fact]
    public async Task OverridesRevertsAndRefusesBadOrSignedOutWrites()
    {
        await using var site = new AdminApiTests.Site();
        using var browser = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.PutAsJsonAsync(
            Events + "/x/score/override", new { number = 80, reason = Reason })).StatusCode);
        await site.SignIn(browser, "owner@example.org");
        var url = await Url(browser);
        var page = await browser.GetFromJsonAsync<JsonElement>(url);
        var version = page.GetProperty("version").GetGuid();

        foreach (var invalid in new object[]
        {
            new { number = -1, reason = Reason, version }, new { number = 101, reason = Reason, version },
            new { number = 80.5, reason = Reason, version }, new { reason = Reason, version },
            new { number = 80, reason = "  nineteen letters!!   \u0007\u0007", version },
            new { number = 80, reason = new string('a', 281), version }
        })
        {
            var refused = await browser.PutAsJsonAsync(url + "/override", invalid);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        }

        var saved = await Send(browser.PutAsJsonAsync(url + "/override",
            new { number = 84, reason = "  Half the trail\u0000 is closed until July.  ", version }));
        Assert.Equal(84, saved.GetProperty("number").GetInt32());
        Assert.True(saved.GetProperty("overridden").GetBoolean());
        Assert.Equal("Half the trail is closed until July.", saved.GetProperty("note").GetProperty("reason").GetString());
        Assert.Equal("Test Editor", saved.GetProperty("note").GetProperty("name").GetString());

        // A page read before that save no longer describes the score.
        Assert.Equal(HttpStatusCode.Conflict,
            (await browser.PostAsJsonAsync(url + "/revert", new { version })).StatusCode);

        var reverted = await Send(browser.PostAsJsonAsync(url + "/revert",
            new { version = saved.GetProperty("version").GetGuid() }));
        Assert.False(reverted.GetProperty("overridden").GetBoolean());
        Assert.Equal(JsonValueKind.Null, reverted.GetProperty("number").ValueKind);
        Assert.Equal(JsonValueKind.Null, reverted.GetProperty("note").ValueKind);
        Assert.Equal(["revert", "override"],
            reverted.GetProperty("history").EnumerateArray().Select(e => e.GetProperty("kind").GetString()));
    }

    [Fact]
    public async Task AcceptsAHeldChangeOnceAndAnOverrideClearsAHold()
    {
        await using var site = new AdminApiTests.Site();
        using var browser = site.Browser();
        await site.SignIn(browser, "owner@example.org");
        var url = await Url(browser);
        var id = url.Split('/')[^2];
        async Task Hold()
        {
            await using var scope = site.Services.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<ScoreStore>();
            var state = await store.Read(id, default);
            var at = site.Clock.GetUtcNow();
            state = state == null ? ScoreState.First(Result(71, "Parents are warm about it.", at))
                : state.Rescored(Result(71, "Parents are warm about it.", at));
            state = state.Rescored(Result(53, "Recent reviews mention rained-off screenings.", at));
            await store.Save(id, state, default);
        }

        await Hold();
        var page = await browser.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(53, page.GetProperty("proposed").GetInt32());
        Assert.Equal("Recent reviews mention rained-off screenings.", page.GetProperty("cause").GetString());
        var version = page.GetProperty("version").GetGuid();
        var accepted = await Send(browser.PostAsJsonAsync(url + "/accept", new { version }));
        Assert.Equal(53, accepted.GetProperty("number").GetInt32());
        Assert.Equal(JsonValueKind.Null, accepted.GetProperty("proposed").ValueKind);
        Assert.Equal("accepted", accepted.GetProperty("history")[0].GetProperty("kind").GetString());
        Assert.Equal(HttpStatusCode.Conflict,
            (await browser.PostAsJsonAsync(url + "/accept", new { version })).StatusCode);

        await Hold();
        page = await browser.GetFromJsonAsync<JsonElement>(url);
        var own = await Send(browser.PutAsJsonAsync(url + "/override",
            new { number = 75, reason = Reason, version = page.GetProperty("version").GetGuid() }));
        Assert.Equal(75, own.GetProperty("number").GetInt32());
        Assert.Equal(JsonValueKind.Null, own.GetProperty("proposed").ValueKind);
        Assert.Equal(53, own.GetProperty("engineNumber").GetInt32());
    }

    [Fact]
    public async Task EditorsDecideLikeOwnersUntilTheyAreRemoved()
    {
        await using var site = new AdminApiTests.Site();
        using var owner = site.Browser();
        await site.SignIn(owner, "owner@example.org");
        var invited = await (await owner.PostAsJsonAsync("/api/admin/admins",
            new { email = "editor@example.org", role = "Editor" })).Content.ReadFromJsonAsync<JsonElement>();
        using var editor = site.Browser();
        await site.SignIn(editor, "editor@example.org");
        var url = await Url(owner);
        var version = (await owner.GetFromJsonAsync<JsonElement>(url)).GetProperty("version").GetGuid();
        var saved = await Send(owner.PutAsJsonAsync(url + "/override", new { number = 80, reason = Reason, version }));
        var reverted = await Send(editor.PostAsJsonAsync(url + "/revert",
            new { version = saved.GetProperty("version").GetGuid() }));
        saved = await Send(editor.PutAsJsonAsync(url + "/override",
            new { number = 70, reason = Reason, version = reverted.GetProperty("version").GetGuid() }));

        var id = invited.EnumerateArray().First(a => a.GetProperty("email").GetString() == "editor@example.org")
            .GetProperty("id").GetString();
        (await owner.DeleteAsync("/api/admin/admins/" + id)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await editor.PostAsJsonAsync(url + "/revert",
            new { version = saved.GetProperty("version").GetGuid() })).StatusCode);
        Assert.Equal(70, (await owner.GetFromJsonAsync<JsonElement>(url)).GetProperty("number").GetInt32());
    }

    private static EngineResult Result(int number, string reason, DateTimeOffset at) => new(number, [],
        [.. EventScore.Factors.Select(_ => new Factor(number, reason))], "fixture-model", "fixture", at);

    private static async Task<string> Url(HttpClient browser)
    {
        var list = await browser.GetFromJsonAsync<JsonElement>(Events);
        return $"{Events}/{list.GetProperty("events")[0].GetProperty("id").GetString()}/score";
    }

    private static async Task<JsonElement> Send(Task<HttpResponseMessage> request)
    {
        var response = await request;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
