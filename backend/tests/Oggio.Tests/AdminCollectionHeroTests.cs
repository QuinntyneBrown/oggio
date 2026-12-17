// Acceptance Test
// Traces to: L2-327, L2-341, L2-357
// Description: An admin uploads a hero or takes one from the library, describes it, and it stays while a collection uses it.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Infrastructure;
using SkiaSharp;

namespace Oggio.Tests;

public sealed class AdminCollectionHeroTests : IAsyncLifetime
{
    private const string Path = "/api/admin/collections";
    private const string Heroes = Path + "/heroes";
    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true"));
    private HttpClient admin = null!;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    private async Task<HttpResponseMessage> Send(byte[] file)
    {
        using var form = AdminApiTests.Form(file);
        return await admin.PostAsync(Heroes, form);
    }

    private async Task<string> Uploaded()
    {
        var response = await Send([.. AdminApiTests.Picture(2400, 1000, SKEncodedImageFormat.Jpeg), .. "private metadata"u8]);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var made = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("", made.GetProperty("alt").GetString());
        return made.GetProperty("photoId").GetString()!;
    }

    private async Task<Guid> Collection(string name) =>
        (await (await admin.PostAsJsonAsync(Path, new { name })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    private Task<HttpResponseMessage> Use(Guid id, int version, object? hero) =>
        admin.PutAsJsonAsync($"{Path}/{id}", new { version, name = "Summer", tagline = "", intro = "", slug = "summer", hero, eventIds = Array.Empty<string>(), sections = AdminCollectionSectionsTests.Made });

    private async Task<JsonElement> Used(Guid id, int version, object? hero)
    {
        var response = await Use(id, version, hero);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<(string? Id, string? Alt)[]> Library() =>
        [.. (await admin.GetFromJsonAsync<JsonElement>(Heroes)).EnumerateArray()
            .Select(x => (x.GetProperty("photoId").GetString(), x.GetProperty("alt").GetString()))];

    private async Task<HttpStatusCode> Photo(string id) => (await admin.GetAsync("/api/admin/photos/" + id)).StatusCode;

    private async Task<bool> Stored(string id)
    {
        await using var scope = site.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<FamilyDb>().AdminPhotos.AnyAsync(photo => photo.Id == Guid.Parse(id));
    }

    private async Task<(string Gallery, string Id)> Cover(string title, string? alt)
    {
        var events = (await admin.GetFromJsonAsync<JsonElement>("/api/admin/events")).GetProperty("events").EnumerateArray();
        var gallery = $"/api/admin/events/{events.First(x => x.GetProperty("title").GetString() == title).GetProperty("id").GetString()}/images";
        var id = (await AdminApiTests.Upload(admin, gallery)).Images[^1].Id;
        if (alt != null) (await admin.PutAsJsonAsync($"{gallery}/{id}/alt", new { alt })).EnsureSuccessStatusCode();
        return (gallery, id);
    }

    [Fact]
    public async Task AnUploadIsCleanedShownAndSavedAsTheHero()
    {
        var id = await Collection("Summer");
        var photo = await Uploaded();
        var bytes = await admin.GetByteArrayAsync("/api/admin/photos/" + photo);
        Assert.False(bytes.AsSpan().EndsWith("private metadata"u8));

        var saved = await Used(id, 1, new { photoId = photo, alt = " Children on a beach ", focus = "bottom" });
        var hero = saved.GetProperty("draft").GetProperty("hero");
        Assert.Equal((photo, "Children on a beach", "bottom"),
            (hero.GetProperty("photoId").GetString(), hero.GetProperty("alt").GetString(), hero.GetProperty("focus").GetString()));
        Assert.Equal("/api/admin/photos/" + photo, saved.GetProperty("row").GetProperty("hero").GetProperty("src").GetString());
        Assert.Equal("changed the hero image", saved.GetProperty("history")[0].GetProperty("summary").GetString());
        Assert.Equal((photo, "Children on a beach"), Assert.Single(await Library()));
    }

    [Theory]
    [InlineData(1600, 900, SKEncodedImageFormat.Png, "This image is 1600 × 900. Choose one at least 2400 × 1000.")]
    [InlineData(2400, 999, SKEncodedImageFormat.Png, "This image is 2400 × 999. Choose one at least 2400 × 1000.")]
    [InlineData(2500, 2500, SKEncodedImageFormat.Jpeg, "Choose an image that is wider than it is tall.")]
    [InlineData(2400, 1000, SKEncodedImageFormat.Webp, "Choose a JPEG or PNG.")]
    public async Task AnImageThatBreaksARuleIsRefusedWithTheRule(int width, int height, SKEncodedImageFormat format, string detail) =>
        await Refused(await Send(AdminApiTests.Picture(width, height, format)), detail);

    [Fact]
    public async Task AFileThatIsNotAnImageOrIsTooLargeIsRefused()
    {
        await Refused(await Send("not an image"u8.ToArray()), "Choose a JPEG or PNG.");
        await Refused(await Send([]), "Choose a JPEG or PNG.");
        await Refused(await Send(new byte[8 * 1024 * 1024 + 1]), "This image is over 8 MB.");
    }

    private static async Task<JsonElement> Refused(HttpResponseMessage response, string detail)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(detail, problem.GetProperty("detail").GetString());
        return problem;
    }

    [Fact]
    public async Task TheLibraryHoldsCollectionsHeroesThenDescribedCoversNewestFirst()
    {
        var (_, first) = await Cover("Swimming", "Children in a pool");
        // Kept in the list once it is over, because it has a photo.
        await Cover("Music", null);
        site.Clock.Advance(TimeSpan.FromDays(1));
        await site.SignIn(admin, "owner@example.org");
        var (_, second) = await Cover("Music", "A drum circle");
        var photo = await Uploaded();
        await Used(await Collection("Summer"), 1, new { photoId = photo, alt = "", focus = "middle" });
        Assert.Equal([(photo, ""), (second, "A drum circle"), (first, "Children in a pool")], await Library());
    }

    [Fact]
    public async Task AHeroThatCannotBeUsedIsRefusedByName()
    {
        var id = await Collection("Summer");
        var photo = await Uploaded();
        const string gone = "That image is no longer here. Choose another.";
        Assert.Equal("hero", (await Refused(await Use(id, 1, new { photoId = Guid.NewGuid().ToString("N"), alt = "", focus = "top" }), gone)).GetProperty("field").GetString());
        await Refused(await Use(id, 1, new { photoId = "../secret", alt = "", focus = "top" }), gone);
        // A photo nobody has described stays private to its event.
        var (_, undescribed) = await Cover("Swimming", null);
        await Refused(await Use(id, 1, new { photoId = undescribed, alt = "", focus = "top" }), gone);
        await Refused(await Use(id, 1, new { photoId = photo, alt = "", focus = "left" }), "Keep the top, middle or bottom in view.");
        Assert.Equal("alt", (await Refused(await Use(id, 1, new { photoId = photo, alt = new string('a', 141), focus = "top" }),
            "Use up to 140 characters.")).GetProperty("field").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await Use(id, 1, new { photoId = photo, alt = "", focus = "top", owner = "me" })).StatusCode);
        // A save that leaves the hero out must not remove it.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"{Path}/{id}",
            new { version = 1, name = "Summer", tagline = "", intro = "", slug = "summer" })).StatusCode);
    }

    [Fact]
    public async Task ACoverDeletedFromItsEventStaysWhileACollectionUsesIt()
    {
        var id = await Collection("Summer");
        var (gallery, cover) = await Cover("Swimming", "Children in a pool");
        await Used(id, 1, new { photoId = cover, alt = "Children in a pool", focus = "middle" });
        (await admin.DeleteAsync($"{gallery}/{cover}")).EnsureSuccessStatusCode();
        site.Clock.Advance(TimeSpan.FromMinutes(2));
        await Cover("Swimming", "Purges what has expired");
        Assert.True(await Stored(cover));
        Assert.Equal(HttpStatusCode.OK, await Photo(cover));

        await Used(id, 2, new { photoId = await Uploaded(), alt = "", focus = "middle" });
        await Cover("Swimming", "Purges again");
        Assert.False(await Stored(cover));
    }

    private async Task<Oggio.Application.Collections.CollectionBook> Book(
        Func<Oggio.Application.Collections.CollectionBook, bool>? change = null)
    {
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == "collections");
        var book = JsonSerializer.Deserialize<Oggio.Application.Collections.CollectionBook>(row.Data)!;
        if (change?.Invoke(book) == true)
        {
            row.Data = JsonSerializer.Serialize(book);
            row.Version = Guid.NewGuid();
            await db.SaveChangesAsync();
        }
        return book;
    }

    [Fact]
    public async Task L2_357_8_AHeroOgGeneratedKeepsItsRecordThroughSavesAndLosesItWithItsPhoto()
    {
        var id = await Collection("Summer");
        // og saves a generated hero as an upload, with the model and prompt beside it.
        var generated = await Uploaded();
        await Book(book =>
        {
            book.Generated[generated] = new("gemini-3-pro-image-preview", "A wide picture of summer", site.Clock.GetUtcNow());
            return true;
        });
        await Used(id, 1, new { photoId = generated, alt = "Children on a beach", focus = "middle" });
        Assert.Equal("gemini-3-pro-image-preview", (await Book()).Generated[generated].Model);

        await Used(id, 2, new { photoId = await Uploaded(), alt = "A pier", focus = "middle" });
        site.Clock.Advance(TimeSpan.FromHours(25));
        await site.SignIn(admin, "owner@example.org");
        await Uploaded();
        Assert.False(await Stored(generated));
        Assert.Empty((await Book()).Generated);
    }

    [Fact]
    public async Task AnUploadNobodyUsedIsRemovedByALaterOne()
    {
        var id = await Collection("Summer");
        var unused = await Uploaded();
        var used = await Uploaded();
        await Used(id, 1, new { photoId = used, alt = "", focus = "middle" });
        site.Clock.Advance(TimeSpan.FromHours(23));
        await site.SignIn(admin, "owner@example.org");
        await Uploaded();
        Assert.True(await Stored(unused));
        site.Clock.Advance(TimeSpan.FromHours(2));
        await site.SignIn(admin, "owner@example.org");
        await Uploaded();
        Assert.Equal((false, true), (await Stored(unused), await Stored(used)));
    }

    [Fact]
    public async Task OnlyAnAdminReachesTheHeroes()
    {
        var photo = await Uploaded();
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Heroes)).StatusCode);
        using var form = AdminApiTests.Form(AdminApiTests.Picture(2400, 1000));
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsync(Heroes, form)).StatusCode);
        // Not public until a published collection uses it.
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"https://oggio.ca/images/collections/{photo}/middle/640.jpg")).StatusCode);
    }
}
