// Acceptance Test
// Traces to: L2-345, L2-346, L2-347, L2-348, L2-349, L2-350
// Description: og adds pictures to one event or a batch, from a file, a manifest, the event's own listing or
// Nano Banana, and removes them, through the same rules and storage as Oggio Admin's Event Images.
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Images;
using SkiaSharp;
namespace Oggio.Tests;

public sealed class OgImagesTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly DateTimeOffset Now = TransferSite.Now;
    private const string Feed = "https://example.org/events.ics";
    private static readonly Listing Walk = TransferSite.Listing("Winter walks", Now.AddDays(3));
    private static readonly Listing Skate = TransferSite.Listing("Family skate", Now.AddDays(1)) with
    {
        Url = "https://rink.example.org/skate", Venue = "Nathan Phillips Square", Category = "Skating"
    };
    private static readonly Listing Past = TransferSite.Listing("Autumn fair", Now.AddDays(-3));
    private static string Id(Listing listing) => Verification.EventId(listing);

    private async Task Events(params Listing[] listings) =>
        await site.Seed(TransferSite.Row(Feed, new(Feed, Now, null, null, listings.Length == 0 ? [Walk, Skate, Past] : listings)));

    private static byte[] Picture(int width = 1800, int height = 1000, byte shade = 90,
        SKEncodedImageFormat format = SKEncodedImageFormat.Jpeg)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(new SKColor(shade, 120, 160));
        using var data = bitmap.Encode(format, 85);
        return data.ToArray();
    }

    private string Save(string name, byte[] bytes)
    {
        var path = site.File(name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private Catalogue Catalogue()
    {
        using var db = site.Db();
        return JsonSerializer.Deserialize<Catalogue>(db.AdminDocuments.Single(d => d.Id == "catalogue").Data)!;
    }

    private int Photos()
    {
        using var db = site.Db();
        return db.AdminPhotos.Count();
    }

    private (int Exit, JsonElement Summary, string Error) Json(params string[] args)
    {
        var result = site.Og([.. args, "--json"]);
        return (result.Exit, JsonDocument.Parse(result.Out).RootElement, result.Error);
    }

    private static long Count(JsonElement summary, string name) => summary.GetProperty("counts").GetProperty(name).GetInt64();

    // A listing page that names a picture, robots.txt that allows it, and the picture.
    private static HttpResponseMessage Organiser(HttpRequestMessage request, byte[] picture, string robots = "",
        string? page = null)
    {
        var path = request.RequestUri!.AbsolutePath;
        if (path == "/robots.txt") return Text(robots, "text/plain");
        if (request.RequestUri.Host == "rink.example.org" && path == "/skate")
            return Text(page ?? """
                <html><head><meta property="og:image" content="/media/skate.jpg">
                <meta property="og:image:alt" content="Families skating under the arches at night"></head></html>
                """, "text/html");
        if (path == "/media/skate.jpg") return new(HttpStatusCode.OK) { Content = Bytes(picture, "image/jpeg") };
        return new(HttpStatusCode.NotFound);
    }

    private static HttpResponseMessage Text(string text, string type) =>
        new(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, type) };

    private static ByteArrayContent Bytes(byte[] bytes, string type)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new(type);
        return content;
    }

    private static HttpResponseMessage Gemini(byte[] picture, string alt = "A family skating on an outdoor rink at dusk") =>
        Text(JsonSerializer.Serialize(new
        {
            candidates = new[] { new { content = new { parts = new object[]
            {
                new { inlineData = new { mimeType = "image/png", data = Convert.ToBase64String(picture) } },
                new { text = alt }
            } } } }
        }), "application/json");

    [Fact]
    public void L2_345_1_HelpListsTheImageCommands()
    {
        var help = site.Og("events", "images", "--help").Out;
        foreach (var expected in new[]
        {
            "og events images set", "og events images fetch", "og events images generate", "og events images apply",
            "og events images remove", "--missing-only", "--limit", "--prompt-template", "--cover", "GEMINI_API_KEY"
        })
            Assert.Contains(expected, help);
        Assert.Equal(0, site.Og("events", "images", "generate", "--help").Exit);
    }

    [Theory]
    [InlineData("events", "images", "fetch", "--local")]
    [InlineData("events", "images", "fetch", "--local", "--event", "a", "--missing-only")]
    [InlineData("events", "images", "fetch", "--local", "--production", "--event", "a")]
    [InlineData("events", "images", "fetch", "--local", "--event", "a", "--limit", "3")]
    [InlineData("events", "images", "fetch", "--local", "--missing-only", "--limit", "0")]
    [InlineData("events", "images", "fetch", "--local", "--missing-only", "--limit", "501")]
    [InlineData("events", "images", "generate", "--local", "--missing-only")]
    [InlineData("events", "images", "generate", "--local", "--event", "a", "--prompt-template", "no placeholder")]
    [InlineData("events", "images", "set", "--local", "--event", "a", "--file", "missing.jpg", "--alt", "x")]
    [InlineData("events", "images", "remove", "--local", "--event", "a")]
    [InlineData("events", "images", "fetch", "--local", "--event", "a", "--dry-run", "--confirm")]
    public void L2_345_2_UsageMistakesExitTwoBeforeOpeningADatabase(params string[] args)
    {
        File.Delete(site.Database);
        var result = site.Og(args);
        Assert.Equal(2, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
        Assert.Empty(site.Requests);
    }

    [Fact]
    public void L2_345_3_AProductionChangeNeedsConfirm()
    {
        var result = Json("events", "images", "fetch", "--production", "--event", "a");
        Assert.Equal(3, result.Exit);
        Assert.Equal("refused", result.Summary.GetProperty("outcome").GetString());
        Assert.Contains("--confirm", result.Error);
    }

    [Fact]
    public async Task L2_346_1_AFileBecomesADescribedCoverInEventImages()
    {
        await Events();
        var original = Picture();
        var result = Json("events", "images", "set", "--local", "--event", Id(Walk), "--file", Save("walk.jpg", original),
            "--alt", "A snowy trail through Lake Park");
        Assert.Equal((0, 1L), (result.Exit, Count(result.Summary, "added")));

        var item = Catalogue().Edits[Id(Walk)];
        var image = Assert.Single(item.Images);
        Assert.Equal(image.Id, item.CoverId);
        Assert.Equal(("A snowy trail through Lake Park", "1800 × 1000", "og · from a file", "file"),
            (image.Alt, image.Dims, image.UploadedBy, image.Origin));
        Assert.Equal($"/api/admin/photos/{image.Id}", image.Src);
        await using var db = site.Db();
        var photo = await db.AdminPhotos.SingleAsync();
        Assert.Equal(("image/jpeg", image.Id), (photo.ContentType, photo.Id.ToString("N")));
        // The stored file is encoded again: nothing of the original bytes survives as such.
        Assert.NotEqual(original, photo.Bytes);
    }

    [Fact]
    public async Task L2_346_2_TheSamePictureAgainIsUnchanged()
    {
        await Events();
        var path = Save("walk.jpg", Picture());
        string[] args = ["events", "images", "set", "--local", "--event", Id(Walk), "--file", path, "--alt", "Trail"];
        Assert.Equal(0, site.Og(args).Exit);
        var again = Json(args);
        Assert.Equal((0, 0L, 1L), (again.Exit, Count(again.Summary, "added"), Count(again.Summary, "unchanged")));
        Assert.Equal(1, Photos());
    }

    [Theory]
    [InlineData(1500, 1000)]
    [InlineData(1000, 1800)]
    public async Task L2_346_3_AFileMustBeLandscapeAndAtLeast1600PixelsWide(int width, int height)
    {
        await Events();
        var result = Json("events", "images", "set", "--local", "--event", Id(Walk),
            "--file", Save("small.jpg", Picture(width, height)), "--alt", "Trail");
        Assert.Equal((5, 1L), (result.Exit, Count(result.Summary, "failed")));
        Assert.Contains("at least 1600 px wide", result.Error);
        Assert.Equal(0, Photos());
    }

    [Fact]
    public async Task L2_346_4_ADryRunChecksThePictureAndWritesNothing()
    {
        await Events();
        var before = Catalogue();
        var result = site.Og("events", "images", "set", "--local", "--event", Id(Walk),
            "--file", Save("walk.jpg", Picture()), "--alt", "Trail", "--dry-run");
        Assert.Equal(0, result.Exit);
        Assert.Contains("1 to add", result.Out);
        Assert.Contains("Nothing was changed", result.Out);
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(Catalogue()));
        Assert.Equal(0, Photos());
    }

    [Fact]
    public async Task L2_346_5_CoverReplacesAnExistingCoverAndKeepsTheOldPicture()
    {
        await Events();
        site.Og("events", "images", "set", "--local", "--event", Id(Walk), "--file", Save("a.jpg", Picture(shade: 10)), "--alt", "First");
        site.Og("events", "images", "set", "--local", "--event", Id(Walk), "--file", Save("b.jpg", Picture(shade: 20)), "--alt", "Second");
        var second = Catalogue().Edits[Id(Walk)];
        Assert.Equal("First", second.Cover!.Alt);
        site.Og("events", "images", "set", "--local", "--event", Id(Walk), "--file", Save("c.jpg", Picture(shade: 30)), "--alt", "Third", "--cover");
        var third = Catalogue().Edits[Id(Walk)];
        Assert.Equal(("Third", 3), (third.Cover!.Alt, third.Images.Length));
    }

    [Fact]
    public async Task L2_346_6_AnUnknownEventIsAUsageError()
    {
        await Events();
        var result = site.Og("events", "images", "set", "--local", "--event", "nope", "--file", Save("a.jpg", Picture()), "--alt", "x");
        Assert.Equal(2, result.Exit);
        Assert.Contains("No event has that ID", result.Error);
    }

    [Fact]
    public async Task L2_347_1_AManifestAddsPicturesToSeveralEvents()
    {
        await Events();
        Save("walk.jpg", Picture(shade: 40));
        site.Web = request => Organiser(request, Picture(1200, 630, 50));
        var manifest = site.Write("images.json", System.Text.Json.Nodes.JsonNode.Parse($$"""
            { "version": 1, "images": [
              { "event": "{{Id(Walk)}}", "file": "walk.jpg", "alt": "A snowy trail", "cover": true },
              { "event": "{{Id(Skate)}}", "source": "listing" } ] }
            """)!);
        var result = Json("events", "images", "apply", "--local", "--input", manifest);
        Assert.Equal((0, 2L), (result.Exit, Count(result.Summary, "added")));
        var catalogue = Catalogue();
        Assert.Equal("A snowy trail", catalogue.Edits[Id(Walk)].Cover!.Alt);
        Assert.Equal("Families skating under the arches at night", catalogue.Edits[Id(Skate)].Cover!.Alt);
    }

    [Fact]
    public async Task L2_347_2_AnInvalidManifestChangesNothing()
    {
        await Events();
        var manifest = site.Write("images.json", System.Text.Json.Nodes.JsonNode.Parse($$"""
            { "version": 1, "images": [
              { "event": "{{Id(Walk)}}", "file": "missing.jpg" },
              { "event": "{{Id(Skate)}}", "source": "listing", "file": "x.jpg" },
              { "source": "generate", "prompt": "no title here", "colour": "red" } ] }
            """)!);
        var result = site.Og("events", "images", "apply", "--local", "--input", manifest);
        Assert.Equal(2, result.Exit);
        foreach (var expected in new[] { "$.images[0].alt  required", "$.images[0].file  notFound", "$.images[1]  fileOrSource",
            "$.images[2].event  required", "$.images[2].prompt  needsTitle", "$.images[2].colour  unknownField" })
            Assert.Contains(expected, result.Error);
        Assert.Equal(0, Photos());
    }

    [Fact]
    public async Task L2_348_1_FetchTakesThePictureTheListingPublishes()
    {
        await Events();
        site.Web = request => Organiser(request, Picture(1200, 630, 60));
        var result = Json("events", "images", "fetch", "--local", "--event", Id(Skate));
        Assert.Equal((0, 1L), (result.Exit, Count(result.Summary, "added")));
        var image = Catalogue().Edits[Id(Skate)].Cover!;
        Assert.Equal(("listing", "https://rink.example.org/media/skate.jpg", "og · from rink.example.org"),
            (image.Origin, image.SourceUrl, image.UploadedBy));
        Assert.All(site.Requests, request => Assert.Equal("rink.example.org", request.RequestUri!.Host));
        Assert.Contains(site.Requests, request => request.RequestUri!.AbsolutePath == "/robots.txt");
        Assert.All(site.Requests, request => Assert.StartsWith("Oggio/", request.Headers.UserAgent.ToString()));
    }

    [Theory]
    [InlineData("""{"@context":"https://schema.org","@type":"Event","image":["https://rink.example.org/media/skate.jpg"]}""")]
    [InlineData("""{"@graph":[{"@type":"Event","image":{"@type":"ImageObject","url":"/media/skate.jpg"}}]}""")]
    public async Task L2_348_2_FetchReadsLinkedDataWhenThereIsNoOpenGraphImage(string linked)
    {
        await Events();
        site.Web = request => Organiser(request, Picture(1200, 630, 70),
            page: $"<html><head><script type=\"application/ld+json\">{linked}</script></head></html>");
        var result = Json("events", "images", "fetch", "--local", "--event", Id(Skate));
        Assert.Equal((0, 1L), (result.Exit, Count(result.Summary, "added")));
        Assert.Equal("Family skate, from the organiser’s listing", Catalogue().Edits[Id(Skate)].Cover!.Alt);
    }

    [Theory]
    [InlineData("User-agent: *\nDisallow: /", null, "does not allow it")]
    [InlineData("", "<html><head><title>No picture</title></head></html>", "names no picture")]
    public async Task L2_348_3_AListingWithoutAnAllowedPictureIsSkipped(string robots, string? page, string reason)
    {
        await Events();
        site.Web = request => Organiser(request, Picture(1200, 630), robots, page);
        var result = Json("events", "images", "fetch", "--local", "--event", Id(Skate));
        Assert.Equal((5, 1L, 0L), (result.Exit, Count(result.Summary, "skipped"), Count(result.Summary, "added")));
        Assert.Contains(reason, result.Error);
        Assert.Equal(0, Photos());
    }

    [Theory]
    [InlineData("https://cdn.example.net/skate.jpg", true)]
    [InlineData("http://cdn.example.net/skate.jpg", false)]
    [InlineData("https://localhost/skate.jpg", false)]
    public async Task L2_348_6_FetchFollowsARedirectOnlyToAPublicHttpsAddress(string location, bool followed)
    {
        await Events();
        site.Web = request =>
        {
            if (request.RequestUri!.AbsolutePath == "/media/skate.jpg")
                return new(HttpStatusCode.Found) { Headers = { Location = new Uri(location) } };
            if (request.RequestUri.Host == "cdn.example.net" && request.RequestUri.AbsolutePath == "/skate.jpg")
                return new(HttpStatusCode.OK) { Content = Bytes(Picture(1200, 630, 99), "image/jpeg") };
            return Organiser(request, []);
        };
        var result = Json("events", "images", "fetch", "--local", "--event", Id(Skate));
        Assert.Equal(followed ? 1L : 0L, Count(result.Summary, "added"));
        if (!followed) Assert.Contains("redirected somewhere og does not follow", result.Error);
        Assert.DoesNotContain(site.Requests, request => request.RequestUri!.Scheme != "https" || request.RequestUri.IsLoopback);
    }

    [Fact]
    public async Task L2_348_4_AWebPictureMustBeAtLeast1024PixelsWide()
    {
        await Events();
        site.Web = request => Organiser(request, Picture(1000, 600));
        var result = Json("events", "images", "fetch", "--local", "--event", Id(Skate));
        Assert.Equal((5, 1L), (result.Exit, Count(result.Summary, "failed")));
        Assert.Contains("at least 1024 px wide", result.Error);
    }

    [Fact]
    public async Task L2_348_5_MissingOnlyChoosesUpcomingEventsWithoutACoverSoonestFirst()
    {
        await Events();
        site.Web = request => request.RequestUri!.AbsolutePath == "/robots.txt" ? Text("", "text/plain") : new(HttpStatusCode.NotFound);
        var result = Json("events", "images", "fetch", "--local", "--missing-only", "--limit", "5", "--dry-run");
        var chosen = result.Summary.GetProperty("counts").GetProperty("events").EnumerateArray()
            .Select(e => e.GetProperty("event").GetString()!).ToArray();
        Assert.Equal([Id(Skate), Id(Walk)], chosen);
    }

    [Fact]
    public async Task L2_349_1_GeneratingWithoutAKeyIsRefusedBeforeAnythingIsRead()
    {
        await Events();
        var result = Json("events", "images", "generate", "--local", "--event", Id(Skate));
        Assert.Equal(3, result.Exit);
        Assert.Contains("GEMINI_API_KEY", result.Error);
        Assert.Contains("aistudio.google.com", result.Error);
        Assert.DoesNotContain("Target:", result.Error);
        Assert.Empty(site.Requests);
    }

    [Fact]
    public async Task L2_349_2_ADryRunEstimatesTheCostWithoutCallingTheModel()
    {
        await Events();
        var result = Json("events", "images", "generate", "--local", "--missing-only", "--limit", "10", "--dry-run");
        Assert.Equal((0, 2L), (result.Exit, Count(result.Summary, "planned")));
        Assert.Equal(0.078m, result.Summary.GetProperty("counts").GetProperty("estimatedCostUsd").GetDecimal());
        Assert.Empty(site.Requests);
        Assert.Equal(0, Photos());
    }

    [Fact]
    public async Task L2_349_3_NanoBananaMakesALabelledPictureFromPublicFacts()
    {
        await Events();
        site.GeminiKey = "test-key-123";
        string? body = null;
        site.Web = request =>
        {
            Assert.Equal("generativelanguage.googleapis.com", request.RequestUri!.Host);
            Assert.Contains("gemini-2.5-flash-image", request.RequestUri.AbsolutePath);
            Assert.Equal("test-key-123", request.Headers.GetValues("x-goog-api-key").Single());
            body = request.Content!.ReadAsStringAsync().Result;
            return Gemini(Picture(1344, 768, 80, SKEncodedImageFormat.Png));
        };
        var result = site.Og("events", "images", "generate", "--local", "--event", Id(Skate), "--json");
        Assert.Equal(0, result.Exit);
        Assert.DoesNotContain("test-key-123", result.Out + result.Error);
        Assert.Contains("Family skate", body);
        Assert.Contains("Nathan Phillips Square", body);
        Assert.Contains("Skating", body);
        Assert.Contains("Do not show identifiable real people", body);
        var image = Catalogue().Edits[Id(Skate)].Cover!;
        Assert.Equal(("generated", "gemini-2.5-flash-image", "og · AI-generated with gemini-2.5-flash-image",
            "A family skating on an outdoor rink at dusk", "1344 × 768"),
            (image.Origin, image.Model, image.UploadedBy, image.Alt, image.Dims));
        Assert.Contains("Family skate", image.Prompt);
        await using var db = site.Db();
        Assert.Equal("image/png", (await db.AdminPhotos.SingleAsync()).ContentType);
    }

    [Fact]
    public async Task L2_349_4_ARefusedKeyStopsTheRunAndSavesNothing()
    {
        await Events();
        site.GeminiKey = "bad";
        site.Web = _ => new(HttpStatusCode.Forbidden);
        var result = Json("events", "images", "generate", "--local", "--missing-only", "--limit", "2");
        Assert.Equal(3, result.Exit);
        Assert.Contains("refused the key", result.Error);
        Assert.Single(site.Requests);
        Assert.Equal(0, Photos());
    }

    [Fact]
    public async Task L2_349_5_APromptTemplateReplacesTheDefaultButKeepsTheRules()
    {
        await Events();
        site.GeminiKey = "key";
        string? body = null;
        site.Web = request =>
        {
            body = request.Content!.ReadAsStringAsync().Result;
            return Gemini(Picture(1344, 768, 81, SKEncodedImageFormat.Png));
        };
        Assert.Equal(0, site.Og("events", "images", "generate", "--local", "--event", Id(Walk),
            "--prompt-template", "A watercolour of {title}").Exit);
        Assert.Contains("A watercolour of Winter walks", body);
        Assert.Contains("Do not show identifiable real people", body);
    }

    [Fact]
    public async Task L2_350_1_RemoveMovesTheCoverToTheNextDescribedPicture()
    {
        await Events();
        site.Og("events", "images", "set", "--local", "--event", Id(Walk), "--file", Save("a.jpg", Picture(shade: 1)), "--alt", "First");
        site.Og("events", "images", "set", "--local", "--event", Id(Walk), "--file", Save("b.jpg", Picture(shade: 2)), "--alt", "Second");
        var first = Catalogue().Edits[Id(Walk)].Cover!;
        var result = Json("events", "images", "remove", "--local", "--event", Id(Walk), "--image", first.Id);
        Assert.Equal((0, 1L), (result.Exit, Count(result.Summary, "removed")));
        var after = Catalogue();
        Assert.Equal("Second", after.Edits[Id(Walk)].Cover!.Alt);
        var deleted = Assert.Single(after.Deleted);
        Assert.Equal((first.Id, "og", Now.AddMinutes(1)), (deleted.Image.Id, deleted.Actor, deleted.Until));
    }

    [Fact]
    public async Task L2_350_2_TheWelcomePickKeepsADescribedCover()
    {
        await Events();
        var result = site.Og("events", "images", "remove", "--local", "--event", AdminEvent.Original.Id, "--image", "original");
        Assert.Equal(3, result.Exit);
        Assert.Contains("Welcome pick", result.Error);
    }

    [Fact]
    public async Task L2_350_3_AnAdminSaveDuringTheRunIsKept()
    {
        await Events();
        site.Fault = point =>
        {
            if (point != "images.prepared") return;
            using var db = site.Db();
            var row = db.AdminDocuments.Single(d => d.Id == "catalogue");
            var state = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
            state.Edits[Id(Skate)] = AdminEvent.From(Skate);
            row.Data = JsonSerializer.Serialize(state);
            row.Version = Guid.NewGuid();
            db.SaveChanges();
        };
        var result = site.Og("events", "images", "set", "--local", "--event", Id(Walk), "--file", Save("a.jpg", Picture()), "--alt", "Trail");
        Assert.Equal(0, result.Exit);
        var catalogue = Catalogue();
        Assert.True(catalogue.Edits.ContainsKey(Id(Skate)));
        Assert.Equal("Trail", catalogue.Edits[Id(Walk)].Cover!.Alt);
        Assert.Equal(1, Photos());
    }

    [Fact]
    public async Task L2_350_4_AFailedSaveLeavesNoPicture()
    {
        await Events();
        site.Fault = point =>
        {
            if (point == "images.photos") throw new IOException("Storage failed.");
        };
        var result = site.Og("events", "images", "set", "--local", "--event", Id(Walk), "--file", Save("a.jpg", Picture()), "--alt", "Trail");
        Assert.Equal(4, result.Exit);
        Assert.Equal(0, Photos());
        Assert.Empty(Catalogue().Edits);
    }
}
