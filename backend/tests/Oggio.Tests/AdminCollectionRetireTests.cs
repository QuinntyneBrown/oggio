// Acceptance Test
// Traces to: L2-330, L2-341
// Description: An admin unpublishes a collection, which can be published again, or deletes it, its page and its address for good.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Collections;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class AdminCollectionRetireTests : IAsyncLifetime
{
    private const string Path = "/api/admin/collections";
    private static readonly string Upload = Guid.NewGuid().ToString("N");
    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true"));
    private HttpClient admin = null!;
    private HttpClient visitor = null!;
    private Guid collection;

    public async Task InitializeAsync()
    {
        admin = site.Browser();
        visitor = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        collection = await Create("Little Ones");
        await Change((db, book) =>
        {
            db.AdminPhotos.Add(new() { Id = Guid.Parse(Upload), Bytes = [1], ContentType = "image/jpeg" });
            book.Uploads[Upload] = site.Clock.GetUtcNow();
        });
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        visitor.Dispose();
        await site.DisposeAsync();
    }

    private async Task<Guid> Create(string name) =>
        (await (await admin.PostAsJsonAsync(Path, new { name })).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

    private async Task Change(Action<FamilyDb, CollectionBook> change)
    {
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = db.AdminDocuments.Single(doc => doc.Id == "collections");
        var book = JsonSerializer.Deserialize<CollectionBook>(row.Data)!;
        change(db, book);
        row.Data = JsonSerializer.Serialize(book);
        await db.SaveChangesAsync();
    }

    private async Task<bool> Kept(string photo)
    {
        var kept = false;
        await Change((db, _) => kept = db.AdminPhotos.Any(x => x.Id == Guid.Parse(photo)));
        return kept;
    }

    private static object Body(int version, string slug = "little-ones", string? goesLiveAt = null, string tagline = "Small outings", string name = "Little Ones") => new
    {
        version, name, tagline, intro = "", slug, hero = new HeroImage(Upload, "Children by a fire", "middle"), eventIds = Array.Empty<string>(),
        sections = new[] { new { kind = "text", heading = "Before you go", text = "Pack water." } }, goesLiveAt
    };

    private async Task<JsonElement> Publish(object body, Guid? id = null) => await Ok(await admin.PostAsJsonAsync($"{Path}/{id ?? collection}/publish", body));
    private Task<HttpResponseMessage> Unpublish(int version, HttpClient? by = null) =>
        (by ?? admin).PostAsJsonAsync($"{Path}/{collection}/unpublish", new { version });
    private Task<HttpResponseMessage> Delete(int version, HttpClient? by = null) => (by ?? admin).DeleteAsync($"{Path}/{collection}?version={version}");
    private async Task<HttpStatusCode> Visit(string slug) => (await visitor.GetAsync("https://oggio.ca/api/collections/" + slug)).StatusCode;
    private static async Task<JsonElement> Ok(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    private static int Version(JsonElement detail) => detail.GetProperty("version").GetInt32();
    private static string? Status(JsonElement detail) => detail.GetProperty("row").GetProperty("status").GetString();

    // L2-330 criterion 9.
    [Fact]
    public async Task UnpublishingTakesThePageDownUntilTheNextPublish()
    {
        var live = await Publish(Body(1));
        var waiting = await Publish(Body(Version(live), goesLiveAt: "2026-12-21T07:00", tagline: "Tiny outings"));
        Assert.Equal(HttpStatusCode.OK, await Visit("little-ones"));

        var draft = await Ok(await Unpublish(Version(waiting)));
        Assert.Equal("draft", Status(draft));
        Assert.Equal(JsonValueKind.Null, draft.GetProperty("row").GetProperty("goesLiveAt").ValueKind);
        Assert.Equal("Tiny outings", draft.GetProperty("draft").GetProperty("tagline").GetString());
        Assert.Equal("unpublished it", draft.GetProperty("history")[0].GetProperty("summary").GetString());
        Assert.Equal(HttpStatusCode.NotFound, await Visit("little-ones"));
        // Already done, so nothing changes.
        Assert.Equal(Version(draft), Version(await Ok(await Unpublish(Version(draft)))));
        // The address is still its own.
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Path, new { name = "Little Ones" })).StatusCode);

        await Publish(Body(Version(draft)));
        Assert.Equal(HttpStatusCode.OK, await Visit("little-ones"));
    }

    // L2-330 criterion 10: every address it ever had stays retired, and its own picture goes.
    [Fact]
    public async Task DeletingRemovesThePageAndRetiresItsAddresses()
    {
        var live = await Publish(Body(1));
        var moved = await Publish(Body(Version(live), slug: "tiny-ones"));
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(Version(moved))).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, await Visit("tiny-ones"));
        Assert.Equal(HttpStatusCode.NotFound, await Visit("little-ones"));
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Path}/{collection}")).StatusCode);
        Assert.Empty((await Ok(await admin.GetAsync(Path))).GetProperty("rows").EnumerateArray());
        foreach (var name in new[] { "Little Ones", "Tiny Ones" })
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(Path, new { name })).StatusCode);
        Assert.False(await Kept(Upload));
        Assert.Equal(HttpStatusCode.NotFound, (await Delete(Version(moved))).StatusCode);
    }

    // Nobody was ever given the address of a draft, so it can be used again.
    [Fact]
    public async Task DeletingADraftLetsItsAddressGo()
    {
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(1)).StatusCode);
        await Create("Little Ones");
    }

    [Fact]
    public async Task AHeroAnotherCollectionUsesStays()
    {
        var live = await Publish(Body(1));
        var other = await Create("Rainy Days");
        await Publish(Body(1, slug: "rainy-days", name: "Rainy Days"), other);
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(Version(live))).StatusCode);
        Assert.True(await Kept(Upload));
        Assert.Equal(HttpStatusCode.OK, await Visit("rainy-days"));
    }

    // The cover of an event belongs to the event, so it outlives a collection that borrowed it.
    [Fact]
    public async Task AnEventsCoverStays()
    {
        var live = await Publish(Body(1));
        await Change((_, book) => book.Uploads.Remove(Upload));
        Assert.Equal(HttpStatusCode.NoContent, (await Delete(Version(live))).StatusCode);
        Assert.True(await Kept(Upload));
    }

    // L2-341 criteria 1 and 5.
    [Fact]
    public async Task OnlyAnAdminRetiresTheVersionTheyOpened()
    {
        var live = await Publish(Body(1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Unpublish(Version(live), visitor)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Delete(Version(live), visitor)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Unpublish(1)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Delete(1)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, await Visit("little-ones"));
    }
}
