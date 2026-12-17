// Acceptance Test
// Traces to: L2-318, L2-319, L2-323, L2-344
// Description: Anyone reads up to fifteen events like one event by its ID. The server chooses, orders and explains them.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

public sealed class EventRecommendationsTests : IAsyncLifetime
{
    // A Wednesday morning in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);
    private const string Library = "https://library.example.org/feed";
    private static readonly Registry Sources = new([new("Toronto", "ical", new(Library), "America/Toronto", true, "https://example.org/terms", [])]);
    private readonly Clock clock = new(Now);
    private readonly AreaEventsTests.Reads reads = new();
    private readonly string file = Path.Combine(Path.GetTempPath(), $"oggio-similar-{Guid.NewGuid():N}.db");
    private WebApplicationFactory<Program> app = null!;
    private HttpClient visitor = null!;

    private static Listing Event(string title, DateTimeOffset start, string venue = "Hall") =>
        new(title, start, start.AddHours(2), venue, 43.65, -79.38, "https://example.org/" + Uri.EscapeDataString(title),
            null, 0, 120, [], null, Category: "Stories");

    private FamilyDb Database() => new(new DbContextOptionsBuilder<FamilyDb>()
        .UseSqlite($"Data Source={file};Pooling=False").AddInterceptors(reads, TestDatabase.NoDiskSync).Options);

    public Task InitializeAsync()
    {
        TestDatabase.Create(file);
        app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing").UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public"))
            .ConfigureServices(services =>
            {
                services.AddScoped(_ => Database());
                services.AddSingleton<TimeProvider>(clock);
                services.AddSingleton(Sources);
            }));
        visitor = app.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        visitor.Dispose();
        await app.DisposeAsync();
        File.Delete(file);
    }

    private async Task Save(params Listing[] listings)
    {
        await using var db = Database();
        using var index = new PublicEventIndex(clock, Sources);
        await new FeedStore(db, index).Put(new(Library, clock.GetUtcNow(), null, null, listings), default);
    }

    private static string Short(Listing item) => Verification.EventId(item)[..16];
    private static string Path_(Listing item, string query = "") => $"/api/events/{Short(item)}/recommendations{query}";
    private async Task<JsonElement> Read(Listing item, string query = "") =>
        JsonDocument.Parse(await visitor.GetStringAsync(Path_(item, query))).RootElement;
    private static string[] Titles(JsonElement answer) =>
        [.. answer.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("event").GetProperty("title").GetString()!)];

    // L2-344 criteria 1, 3 and 4.
    [Fact]
    public async Task AnyoneReadsSimilarEventsBestFirst()
    {
        var story = Event("Animal tales", Now.AddDays(3)) with { MinAge = 3, MaxAge = 8, Price = 0, Provider = "Library" };
        var puppets = Event("Puppets", Now.AddDays(4)) with { MinAge = 4, MaxAge = 10, Price = 2, ImagePath = "/images/puppets.jpg" };
        var bare = Event("Bare", Now.AddDays(20), "Barn") with { Category = null, ImagePath = "https://elsewhere.example.org/a.jpg" };
        await Save(bare, story, puppets);

        var answer = await Read(story);
        Assert.Equal((Short(story), "similar-events-v1"), (answer.GetProperty("eventId").GetString(), answer.GetProperty("model").GetString()));
        Assert.Matches("^[0-9a-f]{16}$", answer.GetProperty("requestId").GetString()!);
        Assert.Equal(["Puppets", "Bare"], Titles(answer));
        var (first, last) = (answer.GetProperty("items")[0], answer.GetProperty("items")[1]);
        // Activity 34, ages 14, venue 10, soon 10 and price 6.
        Assert.Equal((74, "Also at Hall"), (first.GetProperty("score").GetInt32(), first.GetProperty("reason").GetString()));
        Assert.Equal(["activity", "ages", "venue", "soon", "price"], first.GetProperty("signals").EnumerateArray().Select(x => x.GetString()));
        var card = first.GetProperty("event");
        Assert.Equal((Short(puppets), "puppets-hall-" + Short(puppets), "Hall", "Toronto", 2m, "/images/puppets.jpg"),
            (card.GetProperty("id").GetString(), card.GetProperty("slug").GetString(), card.GetProperty("venue").GetString(),
                card.GetProperty("place").GetString(), card.GetProperty("price").GetDecimal(), card.GetProperty("photo").GetString()));
        Assert.Equal((4, 10), (card.GetProperty("ages").GetProperty("min").GetInt32(), card.GetProperty("ages").GetProperty("max").GetInt32()));
        // The start is written where the event is.
        Assert.Equal("2026-12-20T10:00:00-05:00", card.GetProperty("start").GetString());
        Assert.Equal((10, "Nearby in Toronto"), (last.GetProperty("score").GetInt32(), last.GetProperty("reason").GetString()));
        foreach (var absent in new[] { "price", "ages", "photo" })
            Assert.False(last.GetProperty("event").TryGetProperty(absent, out _), absent);
        Assert.Equal(answer.GetProperty("requestId").GetString(), (await Read(story)).GetProperty("requestId").GetString());
        Assert.NotEqual(answer.GetProperty("requestId").GetString(), (await Read(puppets)).GetProperty("requestId").GetString());
    }

    // L2-318 criterion 1.
    [Fact]
    public async Task OnlyUpcomingCertainEventsNearbyAreCandidates()
    {
        var story = Event("Animal tales", Now.AddDays(3));
        await Save(story, story with { Start = Now.AddDays(10), End = Now.AddDays(10).AddHours(1) },
            Event("Good", Now.AddDays(3)),
            Event("Started", Now.AddHours(-1)),
            Event("In Ottawa", Now.AddDays(3)) with { Latitude = 45.42, Longitude = -75.70 },
            Event("Uncertain", Now.AddDays(3)) with { HoursUncertain = true },
            Event("Closed", Now.AddDays(3)) with { RegisterBy = Now.AddHours(-1) });
        Assert.Equal(["Good"], Titles(await Read(story)));
    }

    // L2-318 criterion 7.
    [Fact]
    public async Task CancelledSoldOutAndPoorlyScoredEventsAreLeftOut()
    {
        var story = Event("Animal tales", Now.AddDays(3));
        var (cancelled, full, poor, good) = (Event("Cancelled", Now.AddDays(3)), Event("Full", Now.AddDays(3)), Event("Poor", Now.AddDays(3)), Event("Good", Now.AddDays(4)));
        await Save(story, cancelled, full, poor, good);
        await using (var db = Database())
        {
            db.EventDetails.Add(new() { EventId = Verification.EventId(cancelled), Key = "status", Value = "\"cancelled\"", ChangedBy = "Ada" });
            db.EventDetails.Add(new() { EventId = Verification.EventId(full), Key = "status", Value = "\"sold-out\"", ChangedBy = "Ada" });
            db.AdminDocuments.Add(new() { Id = EventDetailStore.RevisionId, Data = "{}", Version = Guid.NewGuid() });
            await db.SaveChangesAsync();
        }
        await Score(poor, 59);
        await Score(good, 90);
        var answer = await Read(story);
        Assert.Equal(["Good"], Titles(answer));
        Assert.Contains("popular", answer.GetProperty("items")[0].GetProperty("signals").EnumerateArray().Select(x => x.GetString()));
    }

    private async Task Score(Listing item, int number)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var factors = EventScore.Factors.Select(_ => new Factor(number, "A reason from the sources.")).ToArray();
        await scope.ServiceProvider.GetRequiredService<ScoreStore>().Save(Verification.EventId(item),
            ScoreState.First(new(number, [], factors, "model", "prompt", Now)), default);
    }

    // L2-344 criterion 2.
    [Theory]
    [InlineData("", 15)]
    [InlineData("?limit=15", 15)]
    [InlineData("?limit=12", 12)]
    [InlineData("?limit=1", 10)]
    [InlineData("?limit=-4", 10)]
    [InlineData("?limit=900", 15)]
    [InlineData("?limit=many", 15)]
    [InlineData("?limit=", 15)]
    public async Task TheLimitIsTenToFifteen(string query, int count)
    {
        var story = Event("Animal tales", Now.AddDays(3));
        await Save([story, .. Enumerable.Range(0, 20).Select(n => Event("Tales " + n, Now.AddDays(3 + n), "Hall " + n))]);
        Assert.Equal(count, Titles(await Read(story, query)).Length);
    }

    // L2-344 criterion 5.
    [Theory]
    [InlineData("0000000000000000")]
    [InlineData("not-an-id")]
    [InlineData("0123456789ABCDEF")]
    public async Task AnEventWithoutAPageHasNoRecommendations(string id)
    {
        await Save(Event("Known", Now.AddDays(1)));
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/api/events/{id}/recommendations")).StatusCode);
    }

    // L2-344 criterion 6.
    [Fact]
    public async Task AnEventWithNoMatchesHasAnEmptyList()
    {
        var alone = Event("Alone", Now.AddDays(1));
        await Save(alone);
        using var response = await visitor.GetAsync(Path_(alone));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").GetArrayLength());
    }

    // L2-344 criterion 7 and L2-318 criterion 3.
    [Fact]
    public async Task AFinishedEventIsComparedFromToday()
    {
        var story = Event("Animal tales", Now.AddDays(1));
        await Save(story, Event("Soon", Now.AddDays(11)));
        clock.Advance(TimeSpan.FromDays(10));
        var answer = await Read(story);
        Assert.Equal(["Soon"], Titles(answer));
        Assert.Contains("soon", answer.GetProperty("items")[0].GetProperty("signals").EnumerateArray().Select(x => x.GetString()));
        clock.Advance(TimeSpan.FromDays(30));
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(Path_(story))).StatusCode);
    }

    // L2-323 criterion 4.
    [Fact]
    public async Task ARepeatedVisitorAnswerReadsOnlyWhetherEventsChanged()
    {
        var story = Event("Animal tales", Now.AddDays(3));
        await Save(story, Event("Puppets", Now.AddDays(4)));
        var first = await visitor.GetStringAsync(Path_(story));
        reads.Commands.Clear();
        Assert.Equal(first, await visitor.GetStringAsync(Path_(story)));
        Assert.Empty(reads.Commands);
        clock.Advance(TimeSpan.FromSeconds(11));
        Assert.Equal(first, await visitor.GetStringAsync(Path_(story)));
        Assert.DoesNotContain(reads.Commands, sql => sql.Contains("EventScores") || sql.Contains("EventDetails") || sql.Contains("Households"));
        // A new event shows as soon as a check finds it, inside the minute an answer is kept.
        clock.Advance(TimeSpan.FromSeconds(35));
        await Save(story, Event("Puppets", Now.AddDays(4)), Event("Songs", Now.AddDays(4)));
        Assert.Equal(["Puppets", "Songs"], Titles(await Read(story)));
    }

    // L2-323 criterion 5.
    [Fact]
    public async Task SuggestionsCountTowardsTheEventPageLimit()
    {
        var story = Event("Animal tales", Now.AddDays(3));
        await Save(story);
        for (var i = 0; i < EventPageLimiter.Default; i++) Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync(Path_(story))).StatusCode);
        using var refused = await visitor.GetAsync(Path_(story));
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.NotNull(refused.Headers.RetryAfter);
    }
}
