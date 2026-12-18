// Acceptance Test
// Traces to: L2-372
// Description: og adds events to a hand-picked collection and removes them, with the editor's rules, as a draft
// saved over the version it read, and refuses rule-based and scheduled collections.
using System.Text.Json;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;
using SkiaSharp;
namespace Oggio.Tests;

public sealed class OgCollectionEventsTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly DateTimeOffset Now = TransferSite.Now;
    private const string Feed = "https://example.org/events.ics";
    private static readonly Guid WinterId = Guid.Parse("6f0d3c1e-2a4b-4c5d-8e9f-0a1b2c3d4e5f");
    private static readonly Listing Walk = TransferSite.Listing("Winter walks", Now.AddDays(3), 0, Now);
    private static readonly Listing Skate = TransferSite.Listing("Family skate", Now.AddDays(1), 0, Now);
    private static readonly Listing Market = TransferSite.Listing("Night market", Now.AddDays(5), 0, Now);
    private static string Id(Listing listing) => Verification.EventId(listing);

    private static StoredCollection Winter(EventChoice? events = null) => new(WinterId,
        new("Winter weekends", "Warm ideas for cold days", "Indoor play, skating and markets for families in January.",
            "winter-weekends", null, events ?? new("picked", []), [new("text") { Heading = "About", Text = "Ideas for the season." }]))
    {
        Version = 4,
        History = [new("created it", "Ada", Now.AddDays(-3))]
    };

    // Walk and Skate have a described picture; Market has none.
    private async Task Seed(StoredCollection collection)
    {
        await site.Seed(TransferSite.Approved(Feed), TransferSite.Row(Feed, new(Feed, Now, null, null, [Walk, Skate, Market])));
        foreach (var listing in new[] { Walk, Skate })
        {
            var path = site.File(Id(listing) + ".jpg");
            using var bitmap = new SKBitmap(1800, 1000);
            bitmap.Erase(new SKColor(90, 120, 160));
            using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 85);
            File.WriteAllBytes(path, data.ToArray());
            Assert.Equal(0, site.Og("events", "images", "set", "--local", "--event", Id(listing), "--file", path, "--alt", "Families outdoors").Exit);
        }
        var book = new CollectionBook { Collections = [collection] };
        book.Slugs[collection.Draft.Slug] = collection.Id;
        await site.Seed(new AdminDocument { Id = "collections", Data = JsonSerializer.Serialize(book), Version = Guid.NewGuid() });
    }

    private StoredCollection Stored()
    {
        using var db = site.Db();
        return JsonSerializer.Deserialize<CollectionBook>(db.AdminDocuments.Single(d => d.Id == "collections").Data)!.Collections.Single();
    }

    private (int Exit, JsonElement Summary, string Error) Json(params string[] args)
    {
        var result = site.Og([.. args, "--json"]);
        return (result.Exit, JsonDocument.Parse(result.Out).RootElement, result.Error);
    }

    private static string[] Add(params string[] more) =>
        ["collections", "events", "add", "--local", "--collection", "winter-weekends", .. more];

    private static string[] Remove(params string[] more) =>
        ["collections", "events", "remove", "--local", "--collection", "winter-weekends", .. more];

    [Fact]
    public void L2_372_1_HelpListsTheMembershipCommands()
    {
        var result = site.Og("--help");
        Assert.True(result.Exit == 0, result.Error);
        Assert.Contains("og collections events add", result.Out);
        Assert.Contains("og collections events remove", result.Out);
        Assert.Equal(0, site.Og("collections", "events", "--help").Exit);
    }

    [Theory]
    [InlineData("events", "add", "--local", "--collection", "w")]
    [InlineData("events", "add", "--local", "--event", "abc")]
    [InlineData("events", "add", "--collection", "w", "--event", "abc")]
    [InlineData("events", "add", "--local", "--production", "--collection", "w", "--event", "abc")]
    [InlineData("events", "add", "--local", "--collection", "w", "--event", "abc", "--dry-run", "--confirm")]
    [InlineData("events", "remove", "--local", "--collection", "w", "--event", ",")]
    public void L2_372_5_UsageMistakesExitTwoBeforeOpeningADatabase(params string[] args)
    {
        File.Delete(site.Database);
        var result = site.Og(["collections", .. args]);
        Assert.Equal(2, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
    }

    [Fact]
    public async Task L2_372_1_AddingEventsSavesTheDraftOnceWithTheEditorsHistory()
    {
        await Seed(Winter());
        var result = Json(Add("--event", $"{Id(Walk)},{Id(Skate)}"));
        Assert.True(result.Exit == 0, result.Error);
        var saved = Stored();
        Assert.Equal([Id(Walk), Id(Skate)], saved.Draft.Events.EventIds);
        Assert.Equal("picked", saved.Draft.Events.Mode);
        Assert.Equal(5, saved.Version);
        Assert.Equal(("changed the events", "og"), (saved.History[^1].Summary, saved.History[^1].Actor));
        Assert.Null(saved.Live);
    }

    [Fact]
    public async Task L2_372_3_AnEventAlreadyInTheCollectionIsUnchanged()
    {
        await Seed(Winter(new("picked", [Id(Walk)])));
        var result = Json(Add("--event", Id(Walk)));
        Assert.True(result.Exit == 0, result.Error);
        Assert.Equal(4, Stored().Version);
        Assert.Contains("unchanged", result.Error + result.Summary);
    }

    [Fact]
    public async Task L2_372_5_ADryRunSavesNothing()
    {
        await Seed(Winter());
        var result = site.Og(Add("--event", Id(Walk), "--dry-run"));
        Assert.True(result.Exit == 0, result.Error);
        Assert.Contains("would add", result.Error);
        Assert.Empty(Stored().Draft.Events.EventIds);
        Assert.Equal(4, Stored().Version);
    }

    [Fact]
    public async Task L2_372_4_AnEventWithoutAPictureOrUnknownIsRefusedAndNothingIsSaved()
    {
        await Seed(Winter());
        var noPicture = site.Og(Add("--event", $"{Id(Walk)},{Id(Market)}"));
        Assert.Equal(2, noPicture.Exit);
        Assert.Contains("og events images", noPicture.Error);
        var unknown = site.Og(Add("--event", new string('a', 64)));
        Assert.Equal(2, unknown.Exit);
        Assert.Empty(Stored().Draft.Events.EventIds);
        Assert.Equal(4, Stored().Version);
    }

    [Fact]
    public async Task L2_372_1_RemovingEventsSavesTheDraft()
    {
        await Seed(Winter(new("picked", [Id(Walk), Id(Skate)])));
        var result = Json(Remove("--event", Id(Walk)));
        Assert.True(result.Exit == 0, result.Error);
        var saved = Stored();
        Assert.Equal([Id(Skate)], saved.Draft.Events.EventIds);
        Assert.Equal(5, saved.Version);
        Assert.Equal(("changed the events", "og"), (saved.History[^1].Summary, saved.History[^1].Actor));
    }

    [Fact]
    public async Task L2_372_3_RemovingAnEventThatIsNotThereIsUnchanged()
    {
        await Seed(Winter(new("picked", [Id(Skate)])));
        var result = site.Og(Remove("--event", Id(Walk)));
        Assert.True(result.Exit == 0, result.Error);
        Assert.Contains("unchanged", result.Error);
        Assert.Equal(4, Stored().Version);
    }

    [Fact]
    public async Task L2_372_1_AnEventThatIsNoLongerShownCanStillBeRemoved()
    {
        var gone = new string('b', 64);
        await Seed(Winter(new("picked", [Id(Walk), gone])));
        var result = site.Og(Remove("--event", gone));
        Assert.True(result.Exit == 0, result.Error);
        Assert.Equal([Id(Walk)], Stored().Draft.Events.EventIds);
        Assert.Equal(5, Stored().Version);
    }

    [Fact]
    public async Task L2_372_2_RuleBasedAndScheduledCollectionsAreRefused()
    {
        await Seed(Winter(new("rule", []) { Rule = "activity is skating" }));
        var rule = site.Og(Add("--event", Id(Walk)));
        Assert.Equal(2, rule.Exit);
        Assert.Contains("rule", rule.Error);
        Assert.Equal(4, Stored().Version);
    }

    [Fact]
    public async Task L2_372_2_AScheduledCollectionIsRefusedWithExitThree()
    {
        await Seed(Winter() with { GoesLiveAt = Now.AddDays(2) });
        var result = site.Og(Add("--event", Id(Walk)));
        Assert.Equal(3, result.Exit);
        Assert.Equal(4, Stored().Version);
    }

    [Fact]
    public async Task L2_372_1_AnUnknownCollectionIsAUsageError()
    {
        await Seed(Winter());
        var result = site.Og("collections", "events", "add", "--local", "--collection", "nope", "--event", Id(Walk));
        Assert.Equal(2, result.Exit);
        Assert.Equal(4, Stored().Version);
    }
}
