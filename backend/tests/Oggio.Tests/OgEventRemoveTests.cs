// Acceptance Test
// Traces to: L2-371
// Description: og removes events that were imported or created, drops them from hand-picked collections as drafts,
// leaves their pictures, and refuses events that only a source publishes.
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
using Oggio.Infrastructure.Transfer;
using SkiaSharp;
namespace Oggio.Tests;

public sealed class OgEventRemoveTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly DateTimeOffset Now = TransferSite.Now;
    private const string Feed = "https://example.org/events.ics";
    private static readonly Guid WinterId = Guid.Parse("6f0d3c1e-2a4b-4c5d-8e9f-0a1b2c3d4e5f");
    private static readonly Listing Walk = TransferSite.Listing("Winter walks", Now.AddDays(3), 0, Now);
    private static string Id(Listing listing) => Verification.EventId(listing);
    private static string Id(JsonObject listing) => Verification.EventId(JsonSerializer.Deserialize<Listing>(listing.ToJsonString())!);

    private string Picture()
    {
        var path = site.File("poster.jpg");
        using var bitmap = new SKBitmap(1800, 1000);
        bitmap.Erase(new SKColor(90, 120, 160));
        using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 85);
        File.WriteAllBytes(path, data.ToArray());
        return path;
    }

    // Two created events with pictures, one of them hand-picked by a collection, and one event a source publishes.
    private async Task<(string Skate, string Market)> Seed(Func<string, string, StoredCollection>? collection = null)
    {
        await using (var db = site.Db()) await TransferPolicy.Sync(db, new([]), [], default);
        await site.Seed(TransferSite.Approved(Feed), TransferSite.Row(Feed, new(Feed, Now, null, null, [Walk])));
        var skate = EventFile.Listing("Pop-up skate");
        var market = EventFile.Listing("Night market");
        market["Venue"] = "Market Square";
        foreach (var listing in new[] { skate, market })
            Assert.Equal(0, site.Og("events", "create", "--local", "--input", site.Write(Guid.NewGuid().ToString("N") + ".json", listing),
                "--image-file", Picture(), "--alt", "Families outdoors").Exit);
        var winter = (collection ?? ((s, _) => Winter(new("picked", [s]))))(Id(skate), Id(market));
        var book = new CollectionBook { Collections = [winter] };
        book.Slugs[winter.Draft.Slug] = winter.Id;
        await site.Seed(new AdminDocument { Id = "collections", Data = JsonSerializer.Serialize(book), Version = Guid.NewGuid() });
        return (Id(skate), Id(market));
    }

    private static StoredCollection Winter(EventChoice events, CollectionSection[]? sections = null) => new(WinterId,
        new("Winter weekends", "Warm ideas for cold days", "Indoor play, skating and markets for families in January.",
            "winter-weekends", null, events, sections ?? [new("text") { Heading = "About", Text = "Ideas for the season." }]))
    {
        Version = 4,
        History = [new("created it", "Ada", Now.AddDays(-3))]
    };

    private StoredCollection Collection()
    {
        using var db = site.Db();
        return JsonSerializer.Deserialize<CollectionBook>(db.AdminDocuments.Single(d => d.Id == "collections").Data)!.Collections.Single();
    }

    private string[] Titles()
    {
        var path = site.File("export-" + Guid.NewGuid().ToString("N") + ".json");
        Assert.Equal(0, site.Og("events", "export", "--local", "--output", path).Exit);
        return [.. JsonNode.Parse(File.ReadAllText(path))!["feeds"]!.AsArray()
            .SelectMany(feed => feed!["Listings"]!.AsArray().Select(listing => (string)listing!["Title"]!)).Order()];
    }

    private Catalogue Catalogue()
    {
        using var db = site.Db();
        return JsonSerializer.Deserialize<Catalogue>(db.AdminDocuments.Single(d => d.Id == "catalogue").Data)!;
    }

    private (int Exit, JsonElement Summary, string Error) Json(params string[] args)
    {
        var result = site.Og([.. args, "--json"]);
        return (result.Exit, JsonDocument.Parse(result.Out).RootElement, result.Error);
    }

    [Fact]
    public void L2_371_1_HelpListsTheRemoveCommand()
    {
        Assert.Contains("og events remove", site.Og("--help").Out);
        Assert.Equal(0, site.Og("events", "remove", "--help").Exit);
    }

    [Theory]
    [InlineData("events", "remove", "--local")]
    [InlineData("events", "remove", "--event", "abc")]
    [InlineData("events", "remove", "--local", "--production", "--event", "abc")]
    [InlineData("events", "remove", "--local", "--event", ",")]
    [InlineData("events", "remove", "--local", "--event", "abc", "--dry-run", "--confirm")]
    public void L2_371_3_UsageMistakesExitTwoBeforeOpeningADatabase(params string[] args)
    {
        File.Delete(site.Database);
        var result = site.Og(args);
        Assert.Equal(2, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
    }

    [Fact]
    public async Task L2_371_1_ARemovedEventLeavesTheCatalogueAndItsCollectionDraft()
    {
        var (skate, market) = await Seed();
        var result = Json("events", "remove", "--local", "--event", skate);
        Assert.True(result.Exit == 0, result.Error);
        Assert.Equal(["Night market", "Winter walks"], Titles());
        var saved = Collection();
        Assert.Empty(saved.Draft.Events.EventIds);
        Assert.Equal(5, saved.Version);
        Assert.Equal(("changed the events", "og"), (saved.History[^1].Summary, saved.History[^1].Actor));
        // Its picture stays, so creating the event again finds it.
        Assert.Single(Catalogue().Edits[skate].Images);
        Assert.NotEmpty(Catalogue().Edits[market].Images);
    }

    [Fact]
    public async Task L2_371_1_AnEventNoCollectionListsIsRemovedAndTheCollectionIsLeftAlone()
    {
        var (_, market) = await Seed();
        Assert.Equal(0, site.Og("events", "remove", "--local", "--event", market).Exit);
        Assert.Equal(["Pop-up skate", "Winter walks"], Titles());
        Assert.Equal(4, Collection().Version);
    }

    [Fact]
    public async Task L2_371_3_ADryRunNamesWhatWouldGoAndChangesNothing()
    {
        var (skate, _) = await Seed((s, _) => Winter(new("picked", [s]), [new("featured") { EventId = s, Why = "A winter favourite" }]));
        var result = site.Og("events", "remove", "--local", "--event", skate, "--dry-run");
        Assert.Equal(0, result.Exit);
        Assert.Contains("would remove", result.Error);
        Assert.Contains("winter-weekends", result.Error);
        Assert.Contains("features", result.Error);
        Assert.Equal(["Night market", "Pop-up skate", "Winter walks"], Titles());
        Assert.Equal(4, Collection().Version);
    }

    [Fact]
    public async Task L2_371_2_AnEventASourcePublishesIsRefusedAndNothingChanges()
    {
        var (skate, _) = await Seed();
        var result = site.Og("events", "remove", "--local", "--event", $"{skate},{Id(Walk)}");
        Assert.Equal(2, result.Exit);
        Assert.Contains("next refresh", result.Error);
        Assert.Equal(["Night market", "Pop-up skate", "Winter walks"], Titles());
        Assert.Equal(4, Collection().Version);
    }

    [Fact]
    public async Task L2_371_2_AnUnknownEventStopsTheWholeRun()
    {
        var (skate, _) = await Seed();
        var result = site.Og("events", "remove", "--local", "--event", $"{skate},{new string('c', 64)}");
        Assert.Equal(2, result.Exit);
        Assert.Contains("No event has that ID", result.Error);
        Assert.Equal(["Night market", "Pop-up skate", "Winter walks"], Titles());
    }

    [Fact]
    public async Task L2_371_1_AScheduledCollectionIsNotChanged()
    {
        var (skate, _) = await Seed((s, _) => Winter(new("picked", [s])) with { GoesLiveAt = Now.AddDays(2) });
        var result = site.Og("events", "remove", "--local", "--event", skate);
        Assert.Equal(0, result.Exit);
        Assert.Contains("scheduled", result.Error);
        Assert.Equal(["Night market", "Winter walks"], Titles());
        Assert.Equal(4, Collection().Version);
    }

    [Fact]
    public async Task L2_371_1_RemovingTheSameEventTwiceIsAnErrorTheSecondTime()
    {
        var (skate, _) = await Seed();
        Assert.Equal(0, site.Og("events", "remove", "--local", "--event", skate).Exit);
        Assert.Equal(2, site.Og("events", "remove", "--local", "--event", skate).Exit);
    }
}
