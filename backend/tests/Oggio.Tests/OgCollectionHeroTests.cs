// Acceptance Test
// Traces to: L2-357
// Description: og generates a collection's hero with Nano Banana from its name, tagline and description, checks it
// with the hero rules of an upload and saves it to the collection's draft, never to what families see.
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Collections;
using Oggio.Infrastructure;
using SkiaSharp;
namespace Oggio.Tests;

public sealed class OgCollectionHeroTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();

    private static readonly Guid WinterId = Guid.Parse("6f0d3c1e-2a4b-4c5d-8e9f-0a1b2c3d4e5f");
    private static readonly HeroImage LiveHero = new("0123456789abcdef0123456789abcdef", "A snowy park", "top");

    private static StoredCollection Winter() => new(WinterId,
        new("Winter weekends", "Warm ideas for cold days", "Indoor play, skating and markets for families in January.",
            "winter-weekends", null, new("picked", []), []))
    {
        Live = new("Winter weekends", "Warm ideas", "", "winter-weekends", LiveHero, new("picked", []), []),
        PublishedAt = TransferSite.Now.AddDays(-2), Version = 4,
        History = [new("created it", "Ada", TransferSite.Now.AddDays(-3)), new("published it", "Ada", TransferSite.Now.AddDays(-2))]
    };

    private async Task Collections(params StoredCollection[] items)
    {
        var book = new CollectionBook { Collections = [.. items] };
        foreach (var item in items) book.Slugs[item.Draft.Slug] = item.Id;
        await site.Seed(new AdminDocument { Id = "collections", Data = JsonSerializer.Serialize(book), Version = Guid.NewGuid() });
    }

    private CollectionBook Book()
    {
        using var db = site.Db();
        return JsonSerializer.Deserialize<CollectionBook>(db.AdminDocuments.Single(d => d.Id == "collections").Data)!;
    }

    private int Photos()
    {
        using var db = site.Db();
        return db.AdminPhotos.Count();
    }

    private static byte[] Picture(int width = 3168, int height = 1344, SKEncodedImageFormat format = SKEncodedImageFormat.Png,
        bool noise = false)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(new SKColor(40, 110, 170));
        if (noise)
        {
            var random = new Random(7);
            var pixels = new byte[width * height * 4];
            random.NextBytes(pixels);
            for (var i = 3; i < pixels.Length; i += 4) pixels[i] = 255;
            System.Runtime.InteropServices.Marshal.Copy(pixels, 0, bitmap.GetPixels(), pixels.Length);
        }
        using var data = bitmap.Encode(format, 90);
        return data.ToArray();
    }

    // Nano Banana Pro may send its thinking first: a draft picture and text marked as thoughts.
    private static HttpResponseMessage Gemini(byte[] picture, string alt = "Children skating on a frozen pond at dusk") =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new
            {
                candidates = new[] { new { content = new { parts = new object[]
                {
                    new { text = "Planning a wide winter scene", thought = true },
                    new { inlineData = new { mimeType = "image/png", data = Convert.ToBase64String(Picture(800, 343)) }, thought = true },
                    new { inlineData = new { mimeType = "image/png", data = Convert.ToBase64String(picture) } },
                    new { text = alt }
                } } } }
            }), Encoding.UTF8, "application/json")
        };

    private (int Exit, JsonElement Summary, string Error) Json(params string[] args)
    {
        var result = site.Og([.. args, "--json"]);
        return (result.Exit, JsonDocument.Parse(result.Out).RootElement, result.Error);
    }

    private static JsonElement Counts(JsonElement summary) => summary.GetProperty("counts");

    [Fact]
    public void L2_357_1_HelpListsTheHeroCommand()
    {
        foreach (var args in new[] { new[] { "--help" }, ["collections", "--help"], ["collections", "hero", "generate", "--help"] })
        {
            var result = site.Og(args);
            Assert.Equal(0, result.Exit);
            foreach (var expected in new[]
            {
                "og collections hero generate", "--collection", "--keep-in-view", "--name", "--tagline", "--description",
                "--prompt-template", "GEMINI_API_KEY", "Exit codes"
            })
                Assert.Contains(expected, result.Out);
        }
    }

    [Theory]
    [InlineData("--collection", "winter-weekends")]
    [InlineData("--local", "--production", "--collection", "winter-weekends")]
    [InlineData("--local")]
    [InlineData("--local", "--collection", "winter-weekends", "--keep-in-view", "left")]
    [InlineData("--local", "--collection", "winter-weekends", "--prompt-template", "A wide picture of {tagline}")]
    [InlineData("--local", "--collection", "winter-weekends", "--name", "   ")]
    [InlineData("--local", "--collection", "winter-weekends", "--name", "This name is far too long for a collection because it runs on")]
    [InlineData("--local", "--collection", "winter-weekends", "--dry-run", "--confirm")]
    [InlineData("--local", "--collection", "winter-weekends", "--colour", "blue")]
    public void L2_357_2_UsageMistakesExitTwoBeforeOpeningADatabase(params string[] flags)
    {
        File.Delete(site.Database);
        var result = site.Og(["collections", "hero", "generate", .. flags]);
        Assert.Equal(2, result.Exit);
        Assert.DoesNotContain("Target:", result.Error);
        Assert.Empty(site.Requests);
    }

    [Fact]
    public void L2_357_2_LongTaglinesAndDescriptionsAreUsageMistakes()
    {
        File.Delete(site.Database);
        Assert.Equal(2, site.Og("collections", "hero", "generate", "--local", "--collection", "w", "--tagline", new string('a', 101)).Exit);
        Assert.Equal(2, site.Og("collections", "hero", "generate", "--local", "--collection", "w", "--description", new string('a', 601)).Exit);
        Assert.Equal(2, site.Og("collections", "hero", "generate", "--local", "--collection", "w", "--prompt-template",
            "{name}" + new string('a', 1000)).Exit);
    }

    [Fact]
    public async Task L2_357_3_AProductionChangeNeedsConfirmAndGeneratingNeedsAKey()
    {
        await Collections(Winter());
        site.GeminiKey = "key";
        var production = Json("collections", "hero", "generate", "--production", "--collection", "winter-weekends");
        Assert.Equal(3, production.Exit);
        Assert.Contains("--confirm", production.Error);
        Assert.DoesNotContain("Target:", production.Error);

        site.GeminiKey = null;
        var local = Json("collections", "hero", "generate", "--local", "--collection", "winter-weekends");
        Assert.Equal(3, local.Exit);
        Assert.Contains("GEMINI_API_KEY", local.Error);
        Assert.Contains("aistudio.google.com", local.Error);
        Assert.DoesNotContain("Target:", local.Error);
        Assert.Empty(site.Requests);
        Assert.Equal(0, Photos());
    }

    [Fact]
    public async Task L2_357_4_AnUnknownCollectionIsAUsageError()
    {
        await Collections(Winter());
        var result = Json("collections", "hero", "generate", "--local", "--collection", "summer-days", "--dry-run");
        Assert.Equal(2, result.Exit);
        Assert.Contains("No collection has that link. Copy it from Oggio Admin › Collections.", result.Error);
    }

    [Fact]
    public void L2_357_4_NoCollectionsYetIsAUsageError()
    {
        var result = Json("collections", "hero", "generate", "--local", "--collection", "winter-weekends", "--dry-run");
        Assert.Equal(2, result.Exit);
        Assert.Contains("No collection has that link.", result.Error);
    }

    [Fact]
    public async Task L2_357_9_ADryRunShowsThePromptAndTheCostWithoutCallingTheModel()
    {
        await Collections(Winter());
        var before = Book();
        var result = Json("collections", "hero", "generate", "--local", "--collection", "winter-weekends", "--dry-run");
        Assert.Equal(0, result.Exit);
        var counts = Counts(result.Summary);
        Assert.Equal(("winter-weekends", "would generate", 0.134m),
            (counts.GetProperty("collection").GetString(), counts.GetProperty("result").GetString(),
             counts.GetProperty("estimatedCostUsd").GetDecimal()));
        var prompt = counts.GetProperty("prompt").GetString()!;
        foreach (var expected in new[]
        {
            "Winter weekends", "Warm ideas for cold days", "Indoor play, skating and markets", "Do not show identifiable real people",
            "21:9", "alt text"
        })
            Assert.Contains(expected, prompt);
        Assert.DoesNotContain("16:9", prompt);
        Assert.Empty(site.Requests);
        Assert.Equal(0, Photos());
        Assert.Equal(JsonSerializer.Serialize(before), JsonSerializer.Serialize(Book()));
    }

    [Fact]
    public async Task L2_357_4_APublishedSlugFindsTheCollectionToo()
    {
        var renamed = Winter() with { Draft = Winter().Draft with { Slug = "cold-weekends" } };
        await Collections(renamed);
        Assert.Equal(0, site.Og("collections", "hero", "generate", "--local", "--collection", "winter-weekends", "--dry-run").Exit);
        Assert.Equal(0, site.Og("collections", "hero", "generate", "--local", "--collection", "cold-weekends", "--dry-run").Exit);
    }

    [Fact]
    public async Task L2_357_5_6_8_NanoBananaProMakesADraftHeroFromTheCollectionsWords()
    {
        await Collections(Winter());
        site.GeminiKey = "test-key-357";
        JsonNode? body = null;
        site.Web = request =>
        {
            Assert.Equal("generativelanguage.googleapis.com", request.RequestUri!.Host);
            Assert.Equal("/v1beta/models/gemini-3-pro-image-preview:generateContent", request.RequestUri.AbsolutePath);
            Assert.Equal("test-key-357", request.Headers.GetValues("x-goog-api-key").Single());
            body = JsonNode.Parse(request.Content!.ReadAsStringAsync().Result);
            return Gemini(Picture());
        };
        var result = site.Og("collections", "hero", "generate", "--local", "--collection", "winter-weekends",
            "--tagline", "Snow days with small children", "--keep-in-view", "bottom", "--json");
        Assert.True(result.Exit == 0, result.Error);
        Assert.DoesNotContain("test-key-357", result.Out + result.Error);

        var config = body!["generationConfig"]!["imageConfig"]!;
        Assert.Equal(("21:9", "2K"), (config["aspectRatio"]!.GetValue<string>(), config["imageSize"]!.GetValue<string>()));
        var prompt = body["contents"]![0]!["parts"]![0]!["text"]!.GetValue<string>();
        Assert.Contains("Winter weekends", prompt);
        Assert.Contains("Snow days with small children", prompt);
        Assert.DoesNotContain("Warm ideas for cold days", prompt);
        Assert.Contains("Indoor play, skating and markets", prompt);

        var item = Book().Collections.Single();
        var hero = item.Draft.Hero!;
        Assert.Equal(("Children skating on a frozen pond at dusk", "bottom"), (hero.Alt, hero.Focus));
        // The flags shape the prompt only. Families keep the published hero until the team publishes.
        Assert.Equal("Warm ideas for cold days", item.Draft.Tagline);
        Assert.Equal(LiveHero, item.Live!.Hero);
        Assert.Equal(5, item.Version);
        Assert.Equal(("generated the hero image with Nano Banana", "og", TransferSite.Now),
            (item.History[^1].Summary, item.History[^1].Actor, item.History[^1].At));
        var book = Book();
        Assert.True(book.Uploads.ContainsKey(hero.PhotoId));
        var generated = book.Generated[hero.PhotoId];
        Assert.Equal("gemini-3-pro-image-preview", generated.Model);
        Assert.Equal(prompt, generated.Prompt);

        await using var db = site.Db();
        var photo = await db.AdminPhotos.SingleAsync();
        Assert.Equal(hero.PhotoId, photo.Id.ToString("N"));
        using var stored = SKBitmap.Decode(photo.Bytes);
        Assert.Equal((3168, 1344), (stored.Width, stored.Height));

        var summary = Counts(JsonDocument.Parse(result.Out).RootElement);
        Assert.Equal(("added", hero.PhotoId, "bottom"), (summary.GetProperty("result").GetString(),
            summary.GetProperty("image").GetString(), summary.GetProperty("focus").GetString()));
        Assert.Contains(hero.PhotoId, result.Error);
    }

    [Fact]
    public async Task L2_357_8_AScheduledCollectionIsRefusedBecauseItWouldGoLiveUnreviewed()
    {
        await Collections(Winter() with { GoesLiveAt = TransferSite.Now.AddDays(1) });
        site.GeminiKey = "key";
        var result = Json("collections", "hero", "generate", "--local", "--collection", "winter-weekends");
        Assert.Equal(3, result.Exit);
        Assert.Contains("This collection is scheduled to go live. Unschedule it in Oggio Admin first, so that the new hero is reviewed before families see it.",
            result.Error);
        Assert.Empty(site.Requests);
        Assert.Equal(0, Photos());
    }

    [Fact]
    public async Task L2_357_5_APromptTemplateReplacesTheDefaultButKeepsTheRules()
    {
        await Collections(Winter());
        site.GeminiKey = "key";
        string? body = null;
        site.Web = request =>
        {
            body = JsonNode.Parse(request.Content!.ReadAsStringAsync().Result)!["contents"]![0]!["parts"]![0]!["text"]!.GetValue<string>();
            return Gemini(Picture(), alt: "");
        };
        Assert.Equal(0, site.Og("collections", "hero", "generate", "--local", "--collection", "winter-weekends",
            "--name", "Snow \"fun\"", "--prompt-template", "A watercolour of {name}: {tagline}").Exit);
        Assert.Contains("A watercolour of Snow 'fun': Warm ideas for cold days", body);
        Assert.Contains("Do not show identifiable real people", body);
        // Without a sentence from the model, the alt text names the collection as it is stored.
        Assert.Equal("Illustration for Winter weekends", Book().Collections.Single().Draft.Hero!.Alt);
    }

    [Theory]
    [InlineData(2048, 1152)]
    [InlineData(2400, 990)]
    public async Task L2_357_7_APictureTooSmallForAHeroChangesNothing(int width, int height)
    {
        await Collections(Winter());
        site.GeminiKey = "key";
        site.Web = _ => Gemini(Picture(width, height));
        var result = Json("collections", "hero", "generate", "--local", "--collection", "winter-weekends");
        Assert.Equal(4, result.Exit);
        Assert.Contains($"{width} × {height}", result.Error);
        Assert.Contains("2400 × 1000", result.Error);
        Assert.Equal(0, Photos());
        Assert.Null(Book().Collections.Single().Draft.Hero);
    }

    [Fact]
    public async Task L2_357_7_ALargePngIsSavedAsAJpeg()
    {
        await Collections(Winter());
        site.GeminiKey = "key";
        var large = Picture(noise: true);
        Assert.True(large.Length > 8 * 1024 * 1024);
        site.Web = _ => Gemini(large);
        var result = site.Og("collections", "hero", "generate", "--local", "--collection", "winter-weekends");
        Assert.True(result.Exit == 0, result.Error);
        await using var db = site.Db();
        var photo = await db.AdminPhotos.SingleAsync();
        Assert.Equal("image/jpeg", photo.ContentType);
        Assert.True(photo.Bytes.Length <= 8 * 1024 * 1024);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, 3, "refused the key")]
    [InlineData(HttpStatusCode.TooManyRequests, 4, "limiting requests")]
    [InlineData(HttpStatusCode.InternalServerError, 4, "Gemini answered 500")]
    public async Task L2_357_7_AModelFailureChangesNothing(HttpStatusCode status, int exit, string message)
    {
        await Collections(Winter());
        site.GeminiKey = "key";
        site.Web = _ => new(status);
        var result = Json("collections", "hero", "generate", "--local", "--collection", "winter-weekends");
        Assert.Equal(exit, result.Exit);
        Assert.Contains(message, result.Error);
        Assert.Single(site.Requests);
        Assert.Equal(0, Photos());
    }

    [Fact]
    public async Task L2_357_10_AnAdminSaveDuringTheRunIsKept()
    {
        await Collections(Winter());
        site.GeminiKey = "key";
        site.Web = _ => Gemini(Picture());
        var saved = false;
        site.Fault = point =>
        {
            if (point != "hero.prepared" || saved) return;
            saved = true;
            using var db = site.Db();
            var row = db.AdminDocuments.Single(d => d.Id == "collections");
            var book = JsonSerializer.Deserialize<CollectionBook>(row.Data)!;
            var item = book.Collections[0];
            book.Collections[0] = item with
            {
                Draft = item.Draft with { Intro = "Edited in Admin meanwhile." }, Version = item.Version + 1,
                History = [.. item.History, new("changed the introduction", "Ada", TransferSite.Now)]
            };
            row.Data = JsonSerializer.Serialize(book);
            row.Version = Guid.NewGuid();
            db.SaveChanges();
        };
        var result = site.Og("collections", "hero", "generate", "--local", "--collection", "winter-weekends");
        Assert.True(result.Exit == 0, result.Error);
        var stored = Book().Collections.Single();
        Assert.Equal("Edited in Admin meanwhile.", stored.Draft.Intro);
        Assert.NotNull(stored.Draft.Hero);
        Assert.Equal(6, stored.Version);
        Assert.Equal(["created it", "published it", "changed the introduction", "generated the hero image with Nano Banana"],
            stored.History.Select(change => change.Summary));
        Assert.Equal(1, Photos());
    }

    [Fact]
    public async Task L2_357_10_ACollectionDeletedDuringTheRunChangesNothing()
    {
        await Collections(Winter());
        site.GeminiKey = "key";
        site.Web = _ => Gemini(Picture());
        site.Fault = point =>
        {
            if (point != "hero.prepared") return;
            using var db = site.Db();
            var row = db.AdminDocuments.Single(d => d.Id == "collections");
            row.Data = JsonSerializer.Serialize(new CollectionBook());
            row.Version = Guid.NewGuid();
            db.SaveChanges();
        };
        var result = site.Og("collections", "hero", "generate", "--local", "--collection", "winter-weekends");
        Assert.Equal(4, result.Exit);
        Assert.Contains("no longer", result.Error);
        Assert.Equal(0, Photos());
    }
}
