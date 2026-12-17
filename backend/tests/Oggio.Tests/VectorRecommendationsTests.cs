// Acceptance Test
// Traces to: L2-318, L2-319, L2-323, L2-344
// Description: Events are embedded from their public text, and "You may also like" returns an event's nearest neighbours by
// cosine similarity, with the same answer shape, caching and privacy as before.
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Application.Discovery;
using Oggio.Application.Recommendations;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

public sealed class VectorRecommendationsTests : IAsyncLifetime
{
    // A Wednesday morning in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);
    private const string Library = "https://library.example.org/feed";
    private static readonly Registry Sources = new([new("Toronto", "ical", new(Library), "America/Toronto", true, "https://example.org/terms", [])]);
    private readonly Clock clock = new(Now);
    private readonly TopicEmbeddings embeddings = new();
    private readonly string file = Path.Combine(Path.GetTempPath(), $"oggio-vectors-{Guid.NewGuid():N}.db");
    private WebApplicationFactory<Program> app = null!;
    private HttpClient visitor = null!;

    /// <summary>
    /// A stand-in for Azure OpenAI: each word below is one direction, so texts that share words are alike and others
    /// are not. "market" weighs three times as much, to make a weak match.
    /// </summary>
    public sealed class TopicEmbeddings : IEmbeddings
    {
        private static readonly (string[] Words, float Weight)[] Topics =
        [
            (["clay", "pottery", "craft"], 1), (["swim", "pool"], 1), (["story", "stories", "tales"], 1), (["music", "song", "jazz"], 1),
            (["market"], 3)
        ];
        public List<string[]> Calls { get; } = [];
        public Func<string[], bool> Fails { get; set; } = _ => false;

        public Task<float[][]> Embed(IReadOnlyList<string> texts, CancellationToken token)
        {
            Calls.Add([.. texts]);
            if (Fails([.. texts])) throw new HttpRequestException("The model is busy.");
            return Task.FromResult(texts.Select(Vector).ToArray());
        }

        public static float[] Vector(string text)
        {
            var vector = new float[EventVector.Dimensions];
            // Only the title and description count, so a place or a venue never makes two events alike.
            var words = string.Join(' ', text.Split('\n').Where(line => line.StartsWith("Title:") || line.StartsWith("Description:")))
                .ToLowerInvariant().Split([' ', ',', '.', ':', '\''], StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < Topics.Length; i++)
                if (words.Any(Topics[i].Words.Contains)) vector[i] = Topics[i].Weight;
            // Nothing in common with anything.
            if (vector.All(x => x == 0)) vector[100 + Math.Abs(string.GetHashCode(text, StringComparison.Ordinal) % 1000)] = 1;
            return vector;
        }
    }

    private static Listing Event(string title, DateTimeOffset start, string venue = "Hall", double latitude = 43.65, double longitude = -79.38) =>
        new(title, start, start.AddHours(2), venue, latitude, longitude, "https://example.org/" + Uri.EscapeDataString(title),
            null, 0, 120, [], null, Category: "Classes");

    private FamilyDb Database() => new(new DbContextOptionsBuilder<FamilyDb>()
        .UseSqlite($"Data Source={file};Pooling=False").AddInterceptors(TestDatabase.NoDiskSync).Options);

    public Task InitializeAsync()
    {
        TestDatabase.Create(file);
        app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing").UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public"))
            .UseSetting("Recommendations:Engine", "vector")
            .ConfigureServices(services =>
            {
                services.AddScoped(_ => Database());
                services.AddSingleton<TimeProvider>(clock);
                services.AddSingleton(Sources);
                services.AddSingleton<IEmbeddings>(embeddings);
                services.AddScoped<EventEmbedder>();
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

    private async Task<EmbedReport> Embed()
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<EventEmbedder>().Run(default);
    }

    private async Task<string[]> Stored()
    {
        await using var db = Database();
        return [.. (await db.EventEmbeddings.Select(row => row.EventId).ToArrayAsync()).Order()];
    }

    private static string Short(Listing item) => Verification.EventId(item)[..16];
    private async Task<JsonElement> Read(Listing item) =>
        JsonDocument.Parse(await visitor.GetStringAsync($"/api/events/{Short(item)}/recommendations")).RootElement;
    private static string[] Titles(JsonElement answer) =>
        [.. answer.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("event").GetProperty("title").GetString()!)];

    // L2-318 criterion 1.
    [Fact]
    public async Task OnlyNewOrChangedTextIsEmbeddedInBatchesOfAHundred()
    {
        var events = Enumerable.Range(0, 230).Select(n => Event("Class " + n, Now.AddDays(1 + n % 20), "Room " + n)).ToList();
        // Another session of the first event has the same text, so it shares the first one's vector.
        var again = events[0] with { Start = Now.AddDays(25), End = Now.AddDays(25).AddHours(1) };
        var later = Event("Next season", Now.AddDays(45));
        await Save([.. events, again, later]);

        var first = await Embed();
        Assert.Equal([100, 100, 30], embeddings.Calls.Select(call => call.Length));
        Assert.Equal((230, 1, 0, 0), (first.Embedded, first.Reused, first.Unchanged, first.Failed));
        Assert.Equal(231, (await Stored()).Length);
        Assert.DoesNotContain(Verification.EventId(later), await Stored());
        await using (var db = Database())
        {
            var row = await db.EventEmbeddings.SingleAsync(x => x.EventId == Verification.EventId(events[3]));
            var text = Assert.Single(embeddings.Calls.SelectMany(call => call), text => text.StartsWith("Title: Class 3\n", StringComparison.Ordinal));
            Assert.Equal((EventVector.Model, EventText.Hash(text)), (row.Model, row.TextHash));
        }

        embeddings.Calls.Clear();
        var second = await Embed();
        Assert.Empty(embeddings.Calls);
        Assert.Equal(231, second.Unchanged);

        // Staff add a description to one event: only its text changed.
        await using (var db = Database())
        {
            db.EventDetails.Add(new() { EventId = Verification.EventId(events[5]), Key = "summary", Value = "\"Wheel throwing for beginners.\"", ChangedBy = "Ada" });
            db.AdminDocuments.Add(new() { Id = EventDetailStore.RevisionId, Data = "{}", Version = Guid.NewGuid() });
            await db.SaveChangesAsync();
        }
        clock.Advance(TimeSpan.FromMinutes(1));
        await Embed();
        var sent = Assert.Single(embeddings.Calls);
        Assert.Contains("Description: Wheel throwing for beginners.", Assert.Single(sent));
    }

    // L2-318 criterion 3.
    [Fact]
    public async Task AnEventThatLeftTheStoreLosesItsVector()
    {
        var (kept, gone) = (Event("Kept", Now.AddDays(2)), Event("Gone", Now.AddDays(2), "Barn"));
        await Save(kept, gone);
        await Embed();
        await Save(kept);
        // The API notices a change to the stored events within 30 seconds.
        clock.Advance(PublicEventIndex.CheckEvery + TimeSpan.FromSeconds(1));
        Assert.Equal(1, (await Embed()).Removed);
        Assert.Equal([Verification.EventId(kept)], await Stored());
    }

    // L2-318 criterion 2.
    [Fact]
    public async Task AFailedBatchIsLeftOutUntilTheNextRun()
    {
        var pottery = Event("Pottery for kids", Now.AddDays(3));
        var fair = Event("Kids' craft fair", Now.AddDays(4), "Library", 43.77, -79.41);
        await Save(pottery, fair);
        embeddings.Fails = _ => true;
        Assert.Equal(2, (await Embed()).Failed);
        Assert.Empty(await Stored());

        // The page asks: the seed is embedded on demand, but the fair still has no vector.
        embeddings.Fails = _ => false;
        Assert.Empty(Titles(await Read(pottery)));
        Assert.Equal([Verification.EventId(pottery)], await Stored());

        Assert.Equal(1, (await Embed()).Embedded);
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(["Kids' craft fair"], Titles(await Read(pottery)));
    }

    // L2-318 criteria 7 and 8, L2-319 criterion 1 and L2-344 criteria 1 and 3.
    [Fact]
    public async Task AnEventFindsWhatIsAlikeInWhatItIsNotInItsTags()
    {
        // A Thursday. No two of these are on one weekend.
        var pottery = Event("Pottery for kids", Now.AddDays(1)) with { ImagePath = "/images/pottery.jpg" };
        // No shared activity or category, and the closest is in North York.
        var fair = Event("Kids' craft fair", Now.AddDays(2), "Library", 43.77, -79.41) with { Category = "Festivals" };
        var jam = Event("Clay and jazz jam", Now.AddDays(5), "Club", 43.77, -79.41) with { Category = "Music" };
        var market = Event("Craft market", Now.AddDays(2), "Square", 43.77, -79.41);
        var swim = Event("Swim lessons", Now.AddDays(1), "Pool");
        await Save(pottery, fair, jam, market, swim);
        await Embed();

        var answer = await Read(pottery);
        Assert.Equal("vector-events-v2", answer.GetProperty("model").GetString());
        // The craft market is alike, but under 0.35. Swimming shares its category and nothing else.
        Assert.Equal(["Kids' craft fair", "Clay and jazz jam"], Titles(answer));
        var (best, next) = (answer.GetProperty("items")[0], answer.GetProperty("items")[1]);
        Assert.Equal((100, "Similar to Pottery for kids"), (best.GetProperty("score").GetInt32(), best.GetProperty("reason").GetString()));
        Assert.Equal(["similar"], best.GetProperty("signals").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(71, next.GetProperty("score").GetInt32());
        Assert.Equal("North York", best.GetProperty("event").GetProperty("place").GetString());
        Assert.Equal(answer.GetProperty("requestId").GetString(), (await Read(pottery)).GetProperty("requestId").GetString());
    }

    // L2-319 criterion 1.
    [Fact]
    public async Task AFactualReasonIsGivenWhenOneApplies()
    {
        // A Saturday, so the Sunday class is the same weekend.
        var pottery = Event("Pottery for kids", new(2026, 12, 19, 15, 0, 0, TimeSpan.Zero));
        var same = Event("Clay club", Now.AddDays(10));
        var sunday = Event("Craft Sunday", new(2026, 12, 20, 15, 0, 0, TimeSpan.Zero), "Library", 43.77, -79.41);
        var nearby = Event("Clay corner", Now.AddDays(12), "Studio");
        await Save(pottery, same, sunday, nearby);
        await Embed();

        var items = (await Read(pottery)).GetProperty("items").EnumerateArray()
            .ToDictionary(x => x.GetProperty("event").GetProperty("title").GetString()!, x => x);
        Assert.Equal(("Also at Hall", "Same weekend", "Nearby in Toronto"),
            (items["Clay club"].GetProperty("reason").GetString(), items["Craft Sunday"].GetProperty("reason").GetString(),
                items["Clay corner"].GetProperty("reason").GetString()));
        Assert.Equal(["similar", "venue"], items["Clay club"].GetProperty("signals").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(["similar", "weekend"], items["Craft Sunday"].GetProperty("signals").EnumerateArray().Select(x => x.GetString()));
    }

    // L2-318 criteria 4, 5, 6, 8 and 9.
    [Fact]
    public async Task TheSearchWidensWhenTooFewOfTheNearestAreAllowed()
    {
        var pottery = Event("Pottery for kids", Now.AddDays(1));
        var poor = Enumerable.Range(0, 105).Select(n => Event($"Clay hour {n}", Now.AddDays(2).AddMinutes(n), "Studio " + n)).ToArray();
        var good = Enumerable.Range(0, 20).Select(n => Event($"Clay day {n}", Now.AddDays(5).AddMinutes(n), "Shop " + n % 4)).ToArray();
        var far = Event("Clay in Ottawa", Now.AddDays(2), "Ottawa hall", 45.42, -75.70);
        await Save([pottery, .. poor, .. good, far]);
        await Embed();
        foreach (var item in poor) await Score(item, 40);

        var titles = Titles(await Read(pottery));
        // The 105 soonest are under 60 for a visitor. Four from a shop at most, the soonest first.
        Assert.Equal(Enumerable.Range(0, 15).Select(n => $"Clay day {n}"), titles);
        Assert.Equal(15, titles.Length);
        Assert.DoesNotContain("Clay in Ottawa", titles);
    }

    // L2-318 criterion 10.
    [Fact]
    public async Task AnEventWithNoVectorIsEmbeddedOnDemandWhenItCanBe()
    {
        var later = Event("Pottery next season", Now.AddDays(45));
        var fair = Event("Kids' craft fair", Now.AddDays(4), "Library", 43.77, -79.41);
        await Save(later, fair);
        await Embed();
        Assert.Equal([Verification.EventId(fair)], await Stored());
        Assert.Equal(["Kids' craft fair"], Titles(await Read(later)));
        Assert.Contains(Verification.EventId(later), await Stored());
    }

    // L2-318 criterion 13.
    [Fact]
    public async Task NothingIsSuggestedWhileTheVectorsCannotBeRead()
    {
        var pottery = Event("Pottery for kids", Now.AddDays(3));
        var fair = Event("Kids' craft fair", Now.AddDays(4), "Library", 43.77, -79.41);
        await Save(pottery, fair);
        await Embed();
        var embedded = embeddings.Calls.Count;

        // A release adds the table before its grants are applied, so the API cannot read it yet.
        await Run("ALTER TABLE EventEmbeddings RENAME TO Locked");
        Assert.Empty(Titles(await Read(pottery)));
        // Nothing could be kept, so nothing is sent to Azure OpenAI either.
        Assert.Equal(embedded, embeddings.Calls.Count);

        await Run("ALTER TABLE Locked RENAME TO EventEmbeddings");
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(["Kids' craft fair"], Titles(await Read(pottery)));
    }

    private async Task Run(string sql)
    {
        await using var db = Database();
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private async Task Score(Listing item, int number)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var factors = EventScore.Factors.Select(_ => new Factor(number, "A reason from the sources.")).ToArray();
        await scope.ServiceProvider.GetRequiredService<ScoreStore>().Save(Verification.EventId(item),
            ScoreState.First(new(number, [], factors, "model", "prompt", Now)), default);
    }
}

// L2-318 criterion 11.
public sealed class RecommendationSettingsTests
{
    [Theory]
    [InlineData(true, null, null, "vector")]
    [InlineData(true, "points", null, "vector")]
    [InlineData(true, "points", "https://oggio.openai.azure.com/", "vector")]
    [InlineData(false, null, null, "points")]
    [InlineData(false, null, "https://oggio.openai.azure.com/", "vector")]
    [InlineData(false, "points", "https://oggio.openai.azure.com/", "points")]
    [InlineData(false, "vector", null, "vector")]
    [InlineData(false, "VECTOR", null, "vector")]
    public void ProductionAlwaysUsesVectors(bool production, string? engine, string? endpoint, string chosen) =>
        Assert.Equal(chosen, RecommendationSettings.Choose(production, engine, endpoint));

    [Fact]
    public void ProductionRegistersOnlyTheVectorEngine()
    {
        var services = new ServiceCollection();
        services.AddOggioData("Server=localhost;Database=OggioScript;Integrated Security=True", Path.Combine(Path.GetTempPath(), "oggio-model.db"));
        Assert.DoesNotContain(services, service => service.ServiceType == typeof(OfflineRecommendationEngine) ||
            service.ImplementationType == typeof(OfflineRecommendationEngine));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.IsType<VectorRecommendationEngine>(scope.ServiceProvider.GetRequiredService<IRecommendationEngine>());
    }

    [Fact]
    public void ALocalRunWithoutAzureUsesThePointsEngine()
    {
        var services = new ServiceCollection();
        services.AddOggioData(null, Path.Combine(Path.GetTempPath(), "oggio-model.db"));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.IsType<OfflineRecommendationEngine>(scope.ServiceProvider.GetRequiredService<IRecommendationEngine>());
    }

    // L2-323: only an event's public text is sent.
    [Fact]
    public void TheEmbeddedTextIsTheEventsPublicText()
    {
        var start = new DateTimeOffset(2026, 12, 19, 15, 0, 0, TimeSpan.Zero);
        var item = new Listing("Pottery for kids", start, start.AddHours(1), "Clay Studio", 43.65, -79.38, "https://example.org", 12, 6, 12,
            ["Painting"], null, Category: "Classes", Provider: "City");
        var text = EventText.Of(SimilarEvent.From(item, "Toronto", DateOnly.FromDateTime(start.Date)),
            new EventDetails(Summary: "Make a pot.", About: [new string('a', 2100)]));
        Assert.Equal("Title: Pottery for kids\nDescription: Make a pot.\n" + new string('a', 2000 - "Make a pot.\n".Length) +
            "\nVenue: Clay Studio (Classes)\nActivities: arts & crafts\nAges: 6 to 12\nPlace: Toronto\n", text);
        Assert.Equal(64, EventText.Hash(text).Length);
    }
}
