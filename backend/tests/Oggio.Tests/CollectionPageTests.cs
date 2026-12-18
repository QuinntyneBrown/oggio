// Acceptance Test
// Traces to: L2-327, L2-328, L2-332, L2-333, L2-334, L2-342, L2-384
// Description: Anyone reads a published collection by its address. Old addresses move, others are not available, and links carry the collection's own preview.
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Collections;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;
using Oggio.Infrastructure.Discovery;
using SkiaSharp;

namespace Oggio.Tests;

public sealed class CollectionPageTests : IAsyncLifetime
{
    // Saturday 13 June, 8 AM in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 6, 13, 12, 0, 0, TimeSpan.Zero);
    private const string Feed = "https://library.example.org/feed";
    private static readonly Registry Sources = new([new("Toronto", "ical", new(Feed), "America/Toronto", true, "https://example.org/terms", [])]);
    private static readonly Guid Hero = Guid.NewGuid();
    private static readonly Guid Cover = Guid.NewGuid();
    private static readonly Guid Summer = Guid.NewGuid();
    private static readonly Guid Rainy = Guid.NewGuid();
    private readonly Clock clock = new(Now);
    private readonly string file = Path.Combine(Path.GetTempPath(), $"oggio-collections-{Guid.NewGuid():N}.db");
    private readonly string root = Directory.CreateTempSubdirectory("oggio-shell").FullName;
    private WebApplicationFactory<Program> app = null!;
    private HttpClient visitor = null!;

    private static Listing Event(string title, double days, decimal? price = null) =>
        new(title, Now.AddDays(days), Now.AddDays(days).AddHours(1), "Beach", 43.65, -79.38, "https://example.org/" + title.Replace(' ', '-'), price, 0, 120, [], Now);

    private static readonly Listing Canoe = Event("Paddle a canoe", 1, 10) with { MinAge = 6, MaxAge = 120 };
    private static readonly Listing Splash = Event("Splash pad", 2, 0);
    private static readonly Listing Plain = Event("No picture", 3);
    private static readonly Listing Wordless = Event("No words", 3);
    private static readonly Listing Over = Event("Finished", -1);
    private static readonly Listing Unchecked = Event("Not published", 4) with { VerifiedAt = null };
    private static readonly Listing Museum = Event("Museum", 5);
    private static string Id(Listing item) => Verification.EventId(item);

    private static CollectionDraft Draft(string name, string slug, params Listing[] events) => new(name, "Beaches and splash pads",
        "Summer is when it shows.\nEvery week.\n\nNew dates are added.", slug, new(Hero.ToString("N"), "Children on a beach", "bottom"),
        new("picked", [.. events.Select(Id)]), [new("carousel") { Title = "Everything" }]);

    private static CollectionBook Book(CollectionDraft live, params (string Slug, Guid? Id)[] more)
    {
        var book = new CollectionBook
        {
            Collections =
            {
                // The draft has changed since. Families never see it.
                new(Summer, live with { Name = "Unfinished" }) { Live = live, PublishedAt = Now.AddHours(-10) },
                new(Rainy, Draft("Rainy days", "rainy-days", Museum))
            },
            Slugs = { [live.Slug] = Summer, ["rainy-days"] = Rainy }
        };
        foreach (var (slug, id) in more) book.Slugs[slug] = id;
        return book;
    }

    private FamilyDb Database() => new(new DbContextOptionsBuilder<FamilyDb>()
        .UseSqlite($"Data Source={file};Pooling=False").AddInterceptors(TestDatabase.NoDiskSync).Options);

    public async Task InitializeAsync()
    {
        TestDatabase.Create(file);
        File.WriteAllText(Path.Combine(root, "index.html"), """
            <html><head><title>Oggio</title><meta name="description" content="Site" /><link rel="canonical" href="https://oggio.ca/" />
            <meta property="og:image" content="https://oggio.ca/og-image.png" /><meta name="twitter:card" content="summary_large_image" />
            </head><body><og-root></og-root></body></html>
            """);
        app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing").UseWebRoot(root)
            .UseSetting("Admin:Owner", "owner@example.org").UseSetting("Admin:Google:ClientId", "id").UseSetting("Admin:Google:ClientSecret", "secret")
            .ConfigureServices(services =>
            {
                services.AddScoped(_ => Database());
                services.AddSingleton<TimeProvider>(clock);
                services.AddSingleton(Sources);
            }));
        visitor = app.CreateClient(new() { AllowAutoRedirect = false, BaseAddress = new("https://localhost") });

        await using var db = Database();
        using var index = new PublicEventIndex(clock, Sources);
        await new FeedStore(db, index).Put(new(Feed, Now, null, null, [Canoe, Splash, Plain, Wordless, Over, Unchecked, Museum]), default);
        EventImage Image(string alt) => new(Cover.ToString("N"), "", alt, "", "", "", "");
        var catalogue = new Catalogue();
        foreach (var item in new[] { Canoe, Splash, Over, Unchecked, Museum })
            catalogue.Edits[Id(item)] = AdminEvent.From(item) with { CoverId = Cover.ToString("N"), Images = [Image("A " + item.Title)] };
        catalogue.Edits[Id(Wordless)] = AdminEvent.From(Wordless) with { Images = [Image("")] };
        (await db.AdminDocuments.SingleAsync(doc => doc.Id == "catalogue")).Data = JsonSerializer.Serialize(catalogue);
        db.AdminPhotos.Add(new() { Id = Hero, Bytes = Stripes(), ContentType = "image/png" });
        db.AdminPhotos.Add(new() { Id = Cover, Bytes = Stripes(), ContentType = "image/png" });
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        visitor.Dispose();
        await app.DisposeAsync();
        File.Delete(file);
        Directory.Delete(root, true);
    }

    /// <summary>Red at the top, green in the middle and blue at the bottom.</summary>
    private static byte[] Stripes()
    {
        using var surface = SKSurface.Create(new SKImageInfo(2400, 1800));
        surface.Canvas.Clear(SKColors.Green);
        using var paint = new SKPaint { Color = SKColors.Red };
        surface.Canvas.DrawRect(0, 0, 2400, 300, paint);
        paint.Color = SKColors.Blue;
        surface.Canvas.DrawRect(0, 1500, 2400, 300, paint);
        using var image = surface.Snapshot();
        using var bytes = image.Encode(SKEncodedImageFormat.Png, 100);
        return bytes.ToArray();
    }

    private async Task Save(CollectionBook book)
    {
        await using var db = Database();
        var row = await db.AdminDocuments.SingleOrDefaultAsync(doc => doc.Id == CollectionStore.Id);
        if (row == null) db.AdminDocuments.Add(row = new() { Id = CollectionStore.Id, Data = "" });
        row.Data = JsonSerializer.Serialize(book);
        row.Version = Guid.NewGuid();
        await db.SaveChangesAsync();
    }

    private async Task<JsonElement> Read(string slug = "summer") =>
        JsonDocument.Parse(await visitor.GetStringAsync("/api/collections/" + slug)).RootElement;
    private static string[] Titles(JsonElement section) =>
        [.. section.GetProperty("events").EnumerateArray().Select(card => card.GetProperty("title").GetString()!)];

    private async Task<JsonElement[]> Listed() =>
        [.. JsonDocument.Parse(await visitor.GetStringAsync("/api/collections")).RootElement.GetProperty("collections").EnumerateArray()];

    // L2-384 criteria 1 to 3: published collections only, the one published most recently first, with public facts.
    [Fact]
    public async Task TheListHoldsEveryPublishedCollectionNewestFirstAndNeverADraft()
    {
        var book = Book(Draft("Summer by the Water", "summer", Canoe, Splash));
        var rainy = Draft("Rainy days", "rainy-days", Museum);
        book.Collections[1] = new(Rainy, rainy with { Name = "A secret rewrite" }) { Live = rainy, PublishedAt = Now.AddHours(-1) };
        var scheduled = Guid.NewGuid();
        book.Collections.Add(new(scheduled, Draft("Coming soon", "coming-soon", Canoe)) { GoesLiveAt = Now.AddDays(3) });
        book.Slugs["coming-soon"] = scheduled;
        await Save(book);

        var answer = await visitor.GetAsync("/api/collections");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.True(answer.Headers.CacheControl is { Public: true } cache && cache.MaxAge == TimeSpan.FromSeconds(60));
        Assert.False(answer.Headers.Contains("Set-Cookie"));
        var body = await answer.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Coming soon", body);
        Assert.DoesNotContain("A secret rewrite", body);
        Assert.DoesNotContain("Unfinished", body);

        var list = JsonDocument.Parse(body).RootElement.GetProperty("collections").EnumerateArray().ToArray();
        Assert.Equal(["Rainy days", "Summer by the Water"], list.Select(x => x.GetProperty("name").GetString()));
        var summer = list[1];
        Assert.Equal(("summer", "Beaches and splash pads", 2, 0, "2026-06-12"), (summer.GetProperty("slug").GetString(), summer.GetProperty("tagline").GetString(),
            summer.GetProperty("events").GetInt32(), summer.GetProperty("restaurants").GetInt32(), summer.GetProperty("updatedOn").GetString()));
        Assert.Equal([640, 1280, 2400], summer.GetProperty("hero").GetProperty("images").EnumerateArray().Select(x => x.GetProperty("width").GetInt32()));
        Assert.Equal("Children on a beach", summer.GetProperty("hero").GetProperty("alt").GetString());
        Assert.False(summer.GetProperty("hero").TryGetProperty("illustration", out _));
    }

    // L2-384 criterion 2: the collection the team chose leads, and with none chosen the newest does.
    [Fact]
    public async Task TheFeaturedCollectionLeadsTheList()
    {
        var book = Book(Draft("Summer by the Water", "summer", Canoe, Splash));
        var rainy = Draft("Rainy days", "rainy-days", Museum);
        book.Collections[1] = new(Rainy, rainy) { Live = rainy, PublishedAt = Now.AddHours(-1) };
        await Save(book);
        async Task<string[]> Names() => System.Net.Http.Json.HttpClientJsonExtensions.GetFromJsonAsync<JsonElement>(visitor, "/api/collections").Result.GetProperty("collections")
            .EnumerateArray().Select(x => x.GetProperty("name").GetString()!).ToArray();

        Assert.Equal(["Rainy days", "Summer by the Water"], await Names());
        await using (var db = Database()) await Oggio.Api.FeaturedCollection.Save(db, "summer", default);
        Assert.Equal(["Summer by the Water", "Rainy days"], await Names());
        await using (var db = Database()) await Oggio.Api.FeaturedCollection.Save(db, null, default);
        Assert.Equal(["Rainy days", "Summer by the Water"], await Names());
    }

    // L2-384 criterion 8: the team orders the others after the lead.
    [Fact]
    public async Task TheOthersFollowTheLeadInTheOrderTheTeamGave()
    {
        var book = Book(Draft("Summer by the Water", "summer", Canoe, Splash));
        var rainy = Draft("Rainy days", "rainy-days", Museum);
        book.Collections[1] = new(Rainy, rainy) { Live = rainy, PublishedAt = Now.AddHours(-1) };
        var third = Guid.NewGuid();
        var snow = Draft("Snow days", "snow-days", Canoe);
        book.Collections.Add(new(third, snow) { Live = snow, PublishedAt = Now.AddHours(-2) });
        book.Slugs["snow-days"] = third;
        await Save(book);
        async Task<string[]> Slugs() => (await System.Net.Http.Json.HttpClientJsonExtensions.GetFromJsonAsync<JsonElement>(visitor, "/api/collections"))
            .GetProperty("collections").EnumerateArray().Select(x => x.GetProperty("slug").GetString()!).ToArray();

        Assert.Equal(["rainy-days", "snow-days", "summer"], await Slugs());
        await using (var db = Database()) await Oggio.Api.FeaturedCollection.Save(db, "summer", default, ["snow-days", "rainy-days"]);
        Assert.Equal(["summer", "snow-days", "rainy-days"], await Slugs());
        // A collection the order does not name follows the ones it does.
        await using (var db = Database()) await Oggio.Api.FeaturedCollection.Save(db, null, default, ["snow-days"]);
        Assert.Equal(["snow-days", "rainy-days", "summer"], await Slugs());
    }

    // L2-384 criterion 7: nothing published is an empty list, not an error.
    [Fact]
    public async Task NoPublishedCollectionIsAnEmptyListAndATakenDownOneLeaves()
    {
        Assert.Empty(await Listed());
        await Save(Book(Draft("Summer by the Water", "summer", Canoe)));
        Assert.Single(await Listed());
        var book = Book(Draft("Summer by the Water", "summer", Canoe));
        book.Collections[0] = book.Collections[0] with { Live = null, PublishedAt = null };
        await Save(book);
        clock.Advance(TimeSpan.FromSeconds(61));
        Assert.Empty(await Listed());
    }

    // L2-384 criteria 3 and 4, L2-383 criterion 5: places to eat count while they are published; a generated hero is labelled.
    [Fact]
    public async Task OnlyPublishedRestaurantsAreCountedAndAGeneratedHeroIsLabelled()
    {
        var open = Guid.NewGuid();
        var closed = Guid.NewGuid();
        await using (var db = Database())
        {
            db.Restaurants.Add(new() { Id = open, Slug = "pasta-corner", Name = "Pasta Corner", Status = "published" });
            db.Restaurants.Add(new() { Id = closed, Slug = "old-place", Name = "Old Place", Status = "closed" });
            await db.SaveChangesAsync();
        }
        var book = Book(Draft("Summer by the Water", "summer", Canoe) with { RestaurantIds = [open.ToString("N"), closed.ToString("N"), Guid.NewGuid().ToString("N")] });
        book.Generated[Hero.ToString("N")] = new("gemini-3-pro-image-preview", "A private prompt", Now);
        await Save(book);
        var summer = Assert.Single(await Listed());
        Assert.Equal(1, summer.GetProperty("restaurants").GetInt32());
        Assert.True(summer.GetProperty("hero").GetProperty("illustration").GetBoolean());
    }

    // L2-383: a published collection shows its published restaurants in the team's order, and a draft or closed one never.
    [Fact]
    public async Task ACollectionListsItsPublishedRestaurantsInOrder()
    {
        Guid first = Guid.NewGuid(), second = Guid.NewGuid(), draft = Guid.NewGuid(), closed = Guid.NewGuid();
        await using (var db = Database())
        {
            db.Restaurants.Add(new() { Id = first, Slug = "pasta-corner", Name = "Pasta Corner", Status = "published", Hours = "[]" });
            db.Restaurants.Add(new() { Id = second, Slug = "bangkok-table", Name = "Bangkok Table", Status = "published", Hours = "[]" });
            db.Restaurants.Add(new() { Id = draft, Slug = "hidden", Name = "Hidden", Status = "draft", Hours = "[]" });
            db.Restaurants.Add(new() { Id = closed, Slug = "old-place", Name = "Old Place", Status = "closed", Hours = "[]" });
            await db.SaveChangesAsync();
        }
        await Save(Book(Draft("Summer by the Water", "summer", Canoe) with
        {
            RestaurantIds = [second.ToString("N"), draft.ToString("N"), first.ToString("N"), closed.ToString("N"), Guid.NewGuid().ToString("N")]
        }));
        var body = JsonDocument.Parse(await visitor.GetStringAsync("/api/collections/summer/restaurants")).RootElement;
        Assert.Equal(["Bangkok Table", "Pasta Corner"], body.GetProperty("restaurants").EnumerateArray().Select(x => x.GetProperty("name").GetString()));
        // A draft collection has none to show.
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/collections/rainy-days/restaurants")).StatusCode);
    }

    // L2-367 criteria 2 and 4.
    [Fact]
    public async Task AGeneratedHeroIsMarkedAsAnIllustrationAndNothingElseIsSaid()
    {
        await Save(Book(Draft("Summer by the Water", "summer", Canoe)));
        Assert.False((await Read()).GetProperty("hero").TryGetProperty("illustration", out _));

        var book = Book(Draft("Summer by the Water", "summer", Canoe));
        book.Generated[Hero.ToString("N")] = new("gemini-3-pro-image-preview", "A private prompt", Now);
        await Save(book);
        clock.Advance(TimeSpan.FromSeconds(61));
        var body = await visitor.GetStringAsync("/api/collections/summer");
        Assert.True(JsonDocument.Parse(body).RootElement.GetProperty("hero").GetProperty("illustration").GetBoolean());
        Assert.DoesNotContain("A private prompt", body);
        Assert.DoesNotContain("gemini", body);
    }

    // L2-332 criteria 1, 3, 4, 8 and 10, L2-342 criterion 1.
    [Fact]
    public async Task AnyoneReadsThePublishedVersion()
    {
        await Save(Book(Draft("Summer by the Water", "summer", Canoe)));
        var answer = await visitor.GetAsync("/api/collections/summer");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.True(answer.Headers.CacheControl is { Public: true } cache && cache.MaxAge == TimeSpan.FromSeconds(60));
        Assert.False(answer.Headers.Contains("Set-Cookie"));
        var view = JsonDocument.Parse(await answer.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(("Summer by the Water", "summer", 1), (view.GetProperty("name").GetString(), view.GetProperty("slug").GetString(), view.GetProperty("count").GetInt32()));
        // Published at 10 PM the evening before in Toronto.
        Assert.Equal("2026-06-12", view.GetProperty("updatedOn").GetString());
        Assert.Equal(["Summer is when it shows.\nEvery week.", "New dates are added."], view.GetProperty("intro").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal("bottom", view.GetProperty("hero").GetProperty("focus").GetString());
        Assert.Equal([640, 1280, 2400], view.GetProperty("hero").GetProperty("images").EnumerateArray().Select(x => x.GetProperty("width").GetInt32()));

        using var again = new HttpRequestMessage(HttpMethod.Get, "/api/collections/summer");
        again.Headers.IfNoneMatch.Add(answer.Headers.ETag!);
        Assert.Equal(HttpStatusCode.NotModified, (await visitor.SendAsync(again)).StatusCode);
    }

    // L2-332 criterion 5, L2-328 criteria 5 and 9.
    [Fact]
    public async Task OnlyPublishedUpcomingDescribedEventsShowInTheTeamsOrder()
    {
        await Save(Book(Draft("Summer", "summer", Splash, Plain, Over, Unchecked, Wordless, Canoe)));
        var view = await Read();
        Assert.Equal(2, view.GetProperty("count").GetInt32());
        Assert.Equal(["Splash pad", "Paddle a canoe"], Titles(view.GetProperty("sections")[0]));
        var card = view.GetProperty("sections")[0].GetProperty("events")[1];
        Assert.Equal((Id(Canoe)[..16], 10m, "2026-06-14T08:00:00-04:00", 6), (card.GetProperty("id").GetString(), card.GetProperty("price").GetDecimal(),
            card.GetProperty("start").GetString(), card.GetProperty("ages").GetProperty("min").GetInt32()));
        Assert.Equal(("A Paddle a canoe", Canoe.Url), (card.GetProperty("photo").GetProperty("alt").GetString(), card.GetProperty("url").GetString()));
        // L2-342 criterion 4: a card gets a copy made for its size, not the photo as uploaded.
        var src = card.GetProperty("photo").GetProperty("src").GetString()!;
        Assert.EndsWith("?w=640", src);
        using var small = SKBitmap.Decode(await visitor.GetByteArrayAsync(src));
        Assert.Equal((640, 480), (small.Width, small.Height));
        using var whole = SKBitmap.Decode(await visitor.GetByteArrayAsync(src.Split('?')[0]));
        Assert.Equal(2400, whole.Width);
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/api/events/" + card.GetProperty("id").GetString())).StatusCode);

        // An event that ends leaves by itself within the minute an answer is kept.
        clock.Advance(TimeSpan.FromDays(1.5));
        Assert.Equal(["Splash pad"], Titles((await Read()).GetProperty("sections")[0]));
    }

    // L2-329 criterion 9, L2-332 criterion 6.
    [Fact]
    public async Task SectionsKeepTheirOrderAndEmptyOnesAreLeftOut()
    {
        var draft = Draft("Summer", "summer", Canoe, Splash) with
        {
            Sections =
            [
                new("featured") { EventId = Id(Over), Why = "Gone" },
                new("featured") { EventId = Id(Museum), Why = "Calm" },
                new("carousel") { Title = "One", Limit = 1 },
                new("carousel") { Title = "Rainy", Source = Rainy.ToString() },
                new("text") { Heading = "Before you go", Text = "Pack water.\r\n\r\nAnd a hat." },
                new("signup") { Heading = "New dates" }
            ]
        };
        var book = Book(draft);
        await Save(book);
        var sections = (await Read()).GetProperty("sections");
        Assert.Equal(["featured", "carousel", "text"], sections.EnumerateArray().Select(x => x.GetProperty("kind").GetString()));
        Assert.Equal(("Museum", "Calm"), (sections[0].GetProperty("event").GetProperty("title").GetString(), sections[0].GetProperty("why").GetString()));
        Assert.Equal(["Paddle a canoe"], Titles(sections[1]));
        Assert.Equal(["Pack water.", "And a hat."], sections[2].GetProperty("paragraphs").EnumerateArray().Select(x => x.GetString()));

        // The other collection's carousel joins once that collection is published.
        book.Collections[1] = book.Collections[1] with { Live = book.Collections[1].Draft, PublishedAt = Now };
        await Save(book);
        Assert.Equal(["Museum"], Titles((await Read()).GetProperty("sections")[2]));
    }

    // L2-333 criteria 1 and 3.
    [Fact]
    public async Task AnOldAddressMovesAndAnyOtherIsNotAvailable()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/collections/summer")).StatusCode);
        var book = Book(Draft("Summer", "summer", Canoe), ("by-the-sea", Summer), ("retired", null));
        await Save(book);
        foreach (var path in new[] { "/api/collections/", "/c/" })
        {
            var moved = await visitor.GetAsync(path + "by-the-sea?utm_source=mail&x=1");
            Assert.Equal((HttpStatusCode.MovedPermanently, path + "summer?utm_source=mail&x=1"), (moved.StatusCode, moved.Headers.Location?.OriginalString));
            Assert.Equal(TimeSpan.FromSeconds(60), moved.Headers.CacheControl?.MaxAge);
            foreach (var slug in new[] { "rainy-days", "retired", "unknown", "SUMMER", "a%2Fb" })
                Assert.Equal((slug, HttpStatusCode.NotFound), (slug, (await visitor.GetAsync(path + slug)).StatusCode));
        }
        // Unpublished: gone with the next request.
        book.Collections[0] = book.Collections[0] with { Live = null };
        await Save(book);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync("/api/collections/summer")).StatusCode);
    }

    // L2-384: the list page names itself for link previews and search, and is in the sitemap.
    [Fact]
    public async Task TheCollectionsPageCarriesItsOwnPreviewAndIsInTheSitemap()
    {
        await Save(Book(Draft("Summer by the Water", "summer", Canoe)));
        var answer = await visitor.GetAsync("/collections");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var html = await answer.Content.ReadAsStringAsync();
        Assert.Equal("Collections · Oggio", WebUtility.HtmlDecode(Regex.Match(html, "<title>(.*?)</title>").Groups[1].Value));
        foreach (var tag in new[] { """<link rel="canonical" href="https://oggio.ca/collections" />""", """<meta property="og:image" content="https://oggio.ca/og-image.png" />""" })
            Assert.Single(Regex.Matches(html, Regex.Escape(tag)));
        Assert.Contains("<loc>https://oggio.ca/collections</loc>", await visitor.GetStringAsync("/sitemap.xml"));
    }

    // L2-334 criteria 4 and 5, L2-341 criterion 3.
    [Fact]
    public async Task ALinkCarriesTheCollectionsOwnPreview()
    {
        await Save(Book(Draft("Sun & <b>sand</b>", "summer", Canoe)));
        var answer = await visitor.GetAsync("/c/summer");
        Assert.True(answer.Headers.CacheControl is { Public: true } cache && cache.MaxAge == TimeSpan.FromSeconds(60));
        var html = await answer.Content.ReadAsStringAsync();
        Assert.Equal("Sun & <b>sand</b> · Oggio", WebUtility.HtmlDecode(Regex.Match(html, "<title>(.*?)</title>").Groups[1].Value));
        Assert.DoesNotContain("<b>", html);
        var image = $"https://oggio.ca/images/collections/{Hero:N}/bottom/og.jpg";
        foreach (var tag in new[]
                 {
                     """<meta name="description" content="Beaches and splash pads" />""", """<link rel="canonical" href="https://oggio.ca/c/summer" />""",
                     """<meta property="og:url" content="https://oggio.ca/c/summer" />""", """<meta property="og:type" content="website" />""",
                     $"""<meta property="og:image" content="{image}" />""", """<meta property="og:image:alt" content="Children on a beach" />""",
                     """<meta name="twitter:card" content="summary_large_image" />"""
                 })
            Assert.Single(Regex.Matches(html, Regex.Escape(tag)));
        Assert.Contains("<og-root></og-root>", html);

        var missing = await visitor.GetAsync("/c/rainy-days");
        Assert.True(missing.Headers.CacheControl?.NoCache);
        Assert.Contains("""<meta name="robots" content="noindex" />""", await missing.Content.ReadAsStringAsync());

        var map = await visitor.GetStringAsync("/sitemap.xml");
        Assert.Contains("<url><loc>https://oggio.ca/c/summer</loc><lastmod>2026-06-13T02:00:00Z</lastmod></url>", map);
        Assert.DoesNotContain("rainy-days", map);
        Assert.True(map.IndexOf("/c/summer", StringComparison.Ordinal) < map.IndexOf("/e/", StringComparison.Ordinal));
    }

    // L2-299 criterion 6, L2-334 criterion 5.
    [Fact]
    public async Task EventsStayInTheSitemapWhenCollectionsCannotBeRead()
    {
        Assert.Contains("/e/", await visitor.GetStringAsync("/sitemap.xml"));
        await Break();
        var map = await visitor.GetStringAsync("/sitemap.xml");
        Assert.Contains("/e/", map);
        Assert.DoesNotContain("/c/", map);
        // A collection is not called missing when nobody could look.
        Assert.Equal(HttpStatusCode.InternalServerError, (await visitor.GetAsync("/api/collections/summer")).StatusCode);
    }

    // L2-342.
    [Fact]
    public async Task AnOpenCollectionStaysUpWhenTheStoreFails()
    {
        await Save(Book(Draft("Summer", "summer", Canoe)));
        await Read();
        await Break();
        Assert.Equal("Summer", (await Read()).GetProperty("name").GetString());
        Assert.Contains("/c/summer", await visitor.GetStringAsync("/sitemap.xml"));
    }

    private async Task Break()
    {
        await using var db = Database();
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE AdminDocuments RENAME TO Gone");
    }

    // L2-327 criteria 7 and 8.
    [Theory]
    [InlineData("top", "640", 640, 274, "red")]
    [InlineData("middle", "1280", 1280, 549, "green")]
    [InlineData("bottom", "2400", 2400, 1029, "blue")]
    [InlineData("top", "og", 1200, 630, "red")]
    [InlineData("bottom", "email", 1200, 600, "blue")]
    public async Task TheHeroIsCroppedOnItsFocus(string focus, string size, int width, int height, string edge)
    {
        await Save(Book(Draft("Summer", "summer", Canoe)));
        var answer = await visitor.GetAsync($"/images/collections/{Hero:N}/{focus}/{size}.jpg");
        Assert.Equal((HttpStatusCode.OK, "image/jpeg"), (answer.StatusCode, answer.Content.Headers.ContentType?.MediaType));
        Assert.True(answer.Headers.CacheControl is { Public: true } cache && cache.MaxAge == TimeSpan.FromDays(365));
        using var picture = SKBitmap.Decode(await answer.Content.ReadAsByteArrayAsync());
        Assert.Equal((width, height), (picture.Width, picture.Height));
        var colour = picture.GetPixel(width / 2, focus == "bottom" ? height - 5 : 5);
        Assert.Equal(edge, colour.Red > 200 ? "red" : colour.Blue > 200 ? "blue" : "green");
    }

    [Fact]
    public async Task OnlyAPublishedHeroHasAPublicCrop()
    {
        var book = Book(Draft("Summer", "summer", Canoe));
        await Save(book);
        foreach (var path in new[] { $"{Cover:N}/top/640", $"{Hero:N}/left/640", $"{Hero:N}/top/641" })
            Assert.Equal((path, HttpStatusCode.NotFound), (path, (await visitor.GetAsync($"/images/collections/{path}.jpg")).StatusCode));
        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync($"/images/collections/{Hero:N}/top/640.jpg")).StatusCode);
        book.Collections.RemoveAt(0);
        await Save(book);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"/images/collections/{Hero:N}/top/640.jpg")).StatusCode);
    }
}
