// Acceptance Test
// Traces to: L2-318, L2-322, L2-323
// Description: A household's suggestions pass its own rules first and are never kept. A visitor's are public, kept and the same for all.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

public sealed class EventRecommendationsHouseholdTests : IAsyncLifetime
{
    // The household: Leo, 7, likes swimming. Toronto, 30 minutes by car.
    private readonly MorningEmailTests.Morning family = new();
    private static readonly Listing Seed = Event("Family swim", "Pool") with { Interests = ["Swimming"] };
    private readonly Listing[] others =
    [
        Event("Water games", "Pool") with { Interests = ["Swimming"] }, Event("Farm day", "Farm") with { Interests = ["Animals"] },
        Event("Story hour", "Library", hour: 10) with { Interests = ["Books"], Provider = "City library" },
        Event("Film club", "Cinema") with { Interests = ["Films"], Price = 12 },
        Event("Teens only", "Club") with { MinAge = 13, MaxAge = 17 }, Event("Far swim", "Etobicoke") with { Latitude = 43.64, Longitude = -79.5 }
    ];

    private static Listing Event(string title, string venue, int hour = 14) => new(title, MorningEmailTests.At(19, hour, 0),
        MorningEmailTests.At(19, hour + 1, 0), venue, 43.66, -79.36, "https://example.org/" + Uri.EscapeDataString(title), 0, 0, 12, [],
        MorningEmailTests.At(18, 5, 0), Category: "Other", Provider: "Provider of " + title);

    public async Task InitializeAsync()
    {
        await family.Start();
        family.Site.Clock.Set(MorningEmailTests.At(18, 8, 0));
        await Save([Seed, .. others]);
    }

    public async Task DisposeAsync() => await family.DisposeAsync();

    private async Task Save(Listing[] events)
    {
        await using var scope = family.Site.Services.CreateAsyncScope();
        var registry = scope.ServiceProvider.GetRequiredService<Registry>();
        var source = registry.Sources.First(s => s.Approved && s.Format == "toronto-drop-in");
        using var index = new PublicEventIndex(family.Site.Clock, registry);
        await new FeedStore(scope.ServiceProvider.GetRequiredService<FamilyDb>(), index)
            .Put(new(source.Url.AbsoluteUri, family.Site.Clock.GetUtcNow(), null, null, events), default);
    }

    private static readonly string Path = $"/api/events/{Verification.EventId(Seed)[..16]}/recommendations";
    private static string[] Titles(JsonElement answer) =>
        [.. answer.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("event").GetProperty("title").GetString()!).Order()];
    private static async Task<string[]> Read(HttpClient browser) => Titles(await browser.GetFromJsonAsync<JsonElement>(Path));
    private async Task Choose(object personalisation) =>
        (await family.Browser.PutAsJsonAsync("/api/personalisation", personalisation)).EnsureSuccessStatusCode();

    // L2-322 criteria 1 and 2.
    [Fact]
    public async Task AHouseholdsRulesApplyBeforeTheEngineAndAVisitorsNever()
    {
        using var visitor = family.Site.Browser();
        string[] everyone = ["Far swim", "Farm day", "Film club", "Story hour", "Teens only", "Water games"];
        Assert.Equal(everyone, await Read(visitor));
        // Too old for Leo.
        Assert.Equal(["Far swim", "Farm day", "Film club", "Story hour", "Water games"], await Read(family.Browser));

        await Choose(new { level = new Dictionary<string, string> { ["animals"] = "never" } });
        Assert.Equal(["Far swim", "Film club", "Story hour", "Water games"], await Read(family.Browser));
        await Choose(new { level = new { }, priceMax = 10 });
        Assert.Equal(["Far swim", "Farm day", "Story hour", "Water games"], await Read(family.Browser));
        await Choose(new { priceMax = (int?)null, timesOfDay = new[] { "afternoon" } });
        Assert.Equal(["Far swim", "Farm day", "Film club", "Water games"], await Read(family.Browser));
        await Choose(new { timesOfDay = Personalisation.Times, travel = 10 });
        Assert.Equal(["Farm day", "Film club", "Story hour", "Water games"], await Read(family.Browser));
        await Choose(new { travel = 30, mode = "only", only = new[] { "films" } });
        Assert.Equal(["Film club"], await Read(family.Browser));
        Assert.Equal(everyone, await Read(visitor));
    }

    // L2-322 criteria 4 and 5: what it hid leaves the next answer, and comes back with Undo.
    [Fact]
    public async Task AHiddenEventLeavesTheNextAnswerAndUndoReturnsIt()
    {
        await Save([Seed, .. others, Event("Barn day", "Barn") with { Provider = others[1].Provider }]);
        Assert.Contains("Barn day", await Read(family.Browser));
        var farm = Verification.EventId(others[1]);
        // The page knows an event by its short ID.
        (await family.Browser.PostAsJsonAsync("/api/personalisation/not-interested", new { eventId = farm[..16] })).EnsureSuccessStatusCode();
        Assert.DoesNotContain("Farm day", await Read(family.Browser));
        (await family.Browser.PostAsync("/api/personalisation/undo", null)).EnsureSuccessStatusCode();
        Assert.Contains("Farm day", await Read(family.Browser));
        // Muting an organiser takes its other events too.
        (await family.Browser.PostAsJsonAsync("/api/personalisation/not-interested",
            new { eventId = farm[..16], reason = "organiser" })).EnsureSuccessStatusCode();
        Assert.DoesNotContain("Barn day", await Read(family.Browser));
    }

    // L2-318 criterion 7.
    [Fact]
    public async Task APoorScoreLeavesAnEventOutUnlessTheHouseholdSharesItsInterest()
    {
        await using (var scope = family.Site.Services.CreateAsyncScope())
            foreach (var poor in others[..2])
                await scope.ServiceProvider.GetRequiredService<ScoreStore>().Save(Verification.EventId(poor), ScoreState.First(
                    new(40, [], [.. EventScore.Factors.Select(_ => new Factor(40, "A reason."))], "model", "prompt", MorningEmailTests.At(18, 6, 0))), default);
        using var visitor = family.Site.Browser();
        Assert.Equal(["Far swim", "Film club", "Story hour", "Teens only"], await Read(visitor));
        Assert.Equal(["Far swim", "Film club", "Story hour", "Water games"], await Read(family.Browser));
    }

    // L2-322 criterion 6 and L2-323 criteria 1 and 2.
    [Fact]
    public async Task OnlyAVisitorsAnswerMayBeKept()
    {
        using var visitor = family.Site.Browser();
        using var open = await visitor.GetAsync(Path);
        Assert.True(open.Headers.CacheControl is { Public: true, NoStore: false } cache && cache.MaxAge == TimeSpan.FromSeconds(60));
        Assert.Equal(["Cookie"], open.Headers.Vary);
        Assert.False(open.Headers.Contains("Set-Cookie"));
        using var again = new HttpRequestMessage(HttpMethod.Get, Path);
        again.Headers.IfNoneMatch.Add(open.Headers.ETag!);
        using var same = await visitor.SendAsync(again);
        Assert.Equal(HttpStatusCode.NotModified, same.StatusCode);

        using var own = await family.Browser.GetAsync(Path);
        Assert.True(own.Headers.CacheControl is { Private: true, NoStore: true, Public: false });
        Assert.Equal(["Cookie"], own.Headers.Vary);
        Assert.Null(own.Headers.ETag);
        // A household that has not finished setup has no rules yet, so it gets what a visitor gets.
        using var starting = family.Site.Browser();
        (await starting.PostAsync("/api/household", null)).EnsureSuccessStatusCode();
        using var early = await starting.GetAsync(Path);
        Assert.True(early.Headers.CacheControl is { Private: true, NoStore: true });
        Assert.Equal(await open.Content.ReadAsStringAsync(), await early.Content.ReadAsStringAsync());
        // Nor does a missing event's 404 stay in a cache for a household that can see the next one.
        Assert.Equal(HttpStatusCode.NotFound, (await family.Browser.GetAsync("/api/events/0000000000000000/recommendations")).StatusCode);
    }
}
