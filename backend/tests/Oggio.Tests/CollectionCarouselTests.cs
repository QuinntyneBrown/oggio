// Acceptance Test
// Traces to: L2-368, L2-331, L2-140, L2-141, L2-144, L2-249, L2-137
// Description: A carousel on Today fills itself from published collections, combined as the team chose and checked for each household.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;

namespace Oggio.Tests;

public sealed class CollectionCarouselTests : IAsyncLifetime
{
    private const string Admin = "https://admin.oggio.ca/api/admin/carousels";
    private const string Family = "https://oggio.ca/api/today/carousels";
    private const string Choose = "Choose 1 to 5 published or scheduled collections.";
    // Friday 18 December 2026, 10 AM in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
    private static readonly Listing[] Day = [.. Enumerable.Range(0, 10).Select(i => new Listing("Swim " + i,
        // After the sample household's lunch.
        Now.AddHours(4 + 0.75 * i), Now.AddHours(4.5 + 0.75 * i), "Pool " + i, 43.65, -79.38, "https://example.org/" + i, 0, 0, 120, ["Swimming"], Now))];
    private static readonly Listing Teens = Day[4] with { Title = "Teens only", Url = "https://example.org/teens", MinAge = 13 };
    private static readonly Listing Tomorrow = Day[2] with { Title = "Tomorrow", Url = "https://example.org/tomorrow", Start = Now.AddDays(1), End = Now.AddDays(1).AddHours(1) };
    private static readonly Guid Water = Guid.NewGuid();
    private static readonly Guid Free = Guid.NewGuid();
    private static readonly Guid Unfinished = Guid.NewGuid();
    private static readonly string Photo = Guid.NewGuid().ToString("N");
    private static string Id(Listing item) => Verification.EventId(item);
    private static string[] Ids(params int[] days) => [.. days.Select(i => Id(Day[i]))];

    private static readonly string[] WaterEvents = [Id(Teens), Id(Tomorrow), .. Ids(9, 7, 5, 3, 1)];
    private static readonly string[] FreeEvents = Ids(0, 2, 3, 4, 6, 7, 8);

    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true")
        .ConfigureServices(services => services.AddSingleton<IListings>(new StoredListings([.. Day, Teens, Tomorrow]))));
    private HttpClient admin = null!;

    private static StoredCollection Collection(Guid id, string name, string[] events, bool live)
    {
        var draft = new CollectionDraft(name, "", "", name.ToLowerInvariant().Replace(' ', '-'), new(Photo, "Water", "middle"), new("picked", events), []);
        return new(id, draft) { Live = live ? draft : null, PublishedAt = live ? Now.AddDays(-1) : null };
    }

    public async Task InitializeAsync()
    {
        site.Clock.Set(Now);
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == "catalogue");
        var catalogue = JsonSerializer.Deserialize<Catalogue>(row.Data)!;
        foreach (var item in Day.Append(Teens).Append(Tomorrow))
            catalogue.Edits[Id(item)] = AdminEvent.From(item) with { CoverId = Photo, Images = [new(Photo, "", "A pool", "", "", "", "")] };
        row.Data = JsonSerializer.Serialize(catalogue);
        db.AdminDocuments.Add(new() { Id = CollectionStore.Id, Version = Guid.NewGuid(), Data = JsonSerializer.Serialize(new CollectionBook
        {
            Collections = { Collection(Water, "By the Water", WaterEvents, true), Collection(Free, "Free This Week", FreeEvents, true), Collection(Unfinished, "Dinosaur Days", Ids(8), false) }
        }) });
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    private async Task Change(Action<CollectionBook> change)
    {
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == CollectionStore.Id);
        var book = JsonSerializer.Deserialize<CollectionBook>(row.Data)!;
        change(book);
        (row.Data, row.Version) = (JsonSerializer.Serialize(book), Guid.NewGuid());
        await db.SaveChangesAsync();
    }

    private Task Place(Guid id, Func<StoredCollection, StoredCollection> change) => Change(book =>
    {
        var index = book.Collections.FindIndex(item => item.Id == id);
        book.Collections[index] = change(book.Collections[index]);
    });

    private static object Draft(Guid[]? collections, string? combine = "mix", int? limit = 20, int version = 0, string kind = "collections", string? rule = null) => new
    {
        kind, size = "standard", title = "Summer days out", note = "", rule, eventIds = Array.Empty<string>(), version, collections, combine, limit
    };

    private static async Task<JsonElement> Read(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {body}");
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    private async Task<string> Live(params Guid[] collections)
    {
        var id = (await Read(admin.PostAsJsonAsync(Admin, Draft(collections)))).GetProperty("id").GetString()!;
        await Act(id, "publish");
        return id;
    }

    private async Task Act(string id, string action) => await Read(admin.PostAsJsonAsync($"{Admin}/{id}/{action}",
        new { version = (await admin.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("version").GetInt32() }));

    private async Task<JsonElement> Row() => (await admin.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("rows")[0];

    private async Task Refused(string message, object draft, string? id = null)
    {
        var response = id == null ? await admin.PostAsJsonAsync(Admin, draft) : await admin.PutAsJsonAsync($"{Admin}/{id}", draft);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
    }

    private static string[] EventIds(JsonElement from) => [.. from.GetProperty("events").EnumerateArray().Select(x => x.GetProperty("id").GetString()!)];

    private static string[] Mixed(string[][] lists, string combine, int limit) => [.. CollectionMix.Combine(lists, combine, limit).Select(x => x.Id)];

    // Every event is eligible for this household except those for teenagers, for tomorrow and already picked.
    private static async Task<(string[] Water, string[] Free)> Qualifying(HttpClient home)
    {
        var picks = (await home.GetFromJsonAsync<JsonElement>("https://oggio.ca/api/today")).GetProperty("picks").EnumerateArray()
            .Select(x => x.GetProperty("id").GetString()!.ToLowerInvariant()).Append(Id(Teens)).Append(Id(Tomorrow)).ToArray();
        return ([.. WaterEvents.Except(picks)], [.. FreeEvents.Except(picks)]);
    }

    private void Rules(string? value) =>
        site.Services.GetRequiredService<IConfiguration>()["Carousels:ApplyVisibilityRules"] = value;

    [Fact]
    public async Task VisibilityDefaultsToAllSourcesAndCanChangeWithoutRepublishing()
    {
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        var id = await Live(Water, Free);
        await Read(admin.PutAsJsonAsync($"{Admin}/{id}", Draft([Water, Free], "sequence", 6, 1)));
        var expected = WaterEvents.Union(FreeEvents).ToArray();
        async Task<JsonElement> Page() => await home.GetFromJsonAsync<JsonElement>(Family + "/summer-days-out");
        var page = await Page();
        Assert.Equal(expected, EventIds(page));
        Assert.Equal("by-the-water", page.GetProperty("collectionSlug").GetString());
        Rules("false");
        Assert.Equal(page.GetRawText(), (await Page()).GetRawText());
        var list = await home.GetFromJsonAsync<JsonElement>(Family);
        Assert.True(list.GetProperty("unfiltered").GetBoolean());
        Assert.Equal(expected.Length, list.GetProperty("total").GetInt32());
        var row = list.GetProperty("carousels")[0];
        Assert.Equal("by-the-water", row.GetProperty("collectionSlug").GetString());
        Assert.Equal(expected.Take(10), EventIds(row));

        Rules("true");
        var (water, free) = await Qualifying(home);
        Assert.Equal(Mixed([water, free], "sequence", 6), EventIds(await Page()));
        await Place(Water, item => item with { Live = null, PublishedAt = null });
        Assert.Equal("free-this-week", (await Page()).GetProperty("collectionSlug").GetString());
        Rules("false");
        await Place(Free, item => item with { Live = null, PublishedAt = null });
        var empty = await Page();
        Assert.Empty(EventIds(empty));
        Assert.False(empty.TryGetProperty("collectionSlug", out _));
    }

    // L2-137 criterion 3: a card shows the cover the team chose, at its public card size. An Admin address never reaches a family.
    [Fact]
    public async Task CardsShowTheCoverPhotoTheTeamChose()
    {
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        await Live(Water);
        Rules("false");
        var cards = (await home.GetFromJsonAsync<JsonElement>(Family + "/summer-days-out")).GetProperty("events").EnumerateArray()
            .ToDictionary(x => x.GetProperty("id").GetString()!, x => x.GetProperty("imagePath").GetString());
        Assert.Equal(WaterEvents.Length, cards.Count);
        foreach (var id in WaterEvents)
            Assert.Equal($"/api/events/{EventAddress.Short(id)}/photos/{Photo}?w=640", cards[id]);
    }

    [Fact]
    public async Task PreviewDefaultsToAllPublishedMatches()
    {
        var result = await Read(admin.PostAsJsonAsync(Admin + "/preview", Draft([Water, Free], "sequence", 6)));
        Assert.Equal(WaterEvents.Union(FreeEvents), EventIds(result));
        Assert.Contains("Visibility rules off", result.GetProperty("coverage").GetString());
    }

    // L2-331 criterion 5.
    [Theory]
    [InlineData("mix", 30, "a,1,b,2,c,3,4")]
    [InlineData("mix", 3, "a,1,b")]
    [InlineData("sequence", 30, "a,b,c,1,2,3,4")]
    [InlineData("sequence", 4, "a,b,c,1")]
    public void ListsAreCombinedInTheirOwnOrderWithoutRepeats(string combine, int limit, string expected)
    {
        // "b" and "c" are in both. The list that runs out is passed over.
        string[][] lists = [["a", "b", "c"], [], ["1", "b", "2", "c", "3", "4"]];
        Assert.Equal(expected.Split(','), Mixed(lists, combine, limit));
        // An event in two lists comes from the one that gave it.
        Assert.Equal([("b", 0), ("2", 2)], CollectionMix.Combine(lists, combine, 30).Where(x => x.Id is "b" or "2"));
        Assert.Empty(Mixed([], combine, limit));
    }

    // L2-331 criteria 5 and 6.
    [Fact]
    public async Task TodayCombinesTheQualifyingEventsOfEachCollection()
    {
        Rules("true");
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        var (water, free) = await Qualifying(home);
        var id = await Live(Water, Free);
        var answer = await home.GetStringAsync(Family);
        var carousel = JsonSerializer.Deserialize<JsonElement>(answer).GetProperty("carousels")[0];
        var expected = Mixed([water, free], "mix", 20);
        Assert.Equal("Summer days out", carousel.GetProperty("title").GetString());
        Assert.Equal(expected.Length, carousel.GetProperty("count").GetInt32());
        Assert.Equal(expected.Take(10), EventIds(carousel));
        Assert.Equal("by-the-water", carousel.GetProperty("collectionSlug").GetString());
        Assert.DoesNotContain(Water.ToString(), answer);
        Assert.DoesNotContain("By the Water", answer);

        await Read(admin.PutAsJsonAsync($"{Admin}/{id}", Draft([Free, Water], "sequence", 6, 1)));
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/summer-days-out");
        Assert.Equal(Mixed([free, water], "sequence", 6), EventIds(page));
    }

    // L2-331 criterion 7.
    [Fact]
    public async Task ACollectionTakesPartWhileItIsPublished()
    {
        Rules("true");
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        var (water, free) = await Qualifying(home);
        await Place(Water, item => item with { Live = null, PublishedAt = null, GoesLiveAt = Now.AddHours(1) });
        await Live(Water, Free);
        async Task<string[]> Shown() => (await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").EnumerateArray().SelectMany(EventIds).ToArray();
        Assert.Equal(free, await Shown());

        await Place(Water, item => item with { Live = item.Draft, PublishedAt = Now, GoesLiveAt = null });
        Assert.Equal(Mixed([water, free], "mix", 20).Take(10), await Shown());

        await Change(book => book.Collections.RemoveAll(item => item.Id == Free));
        Assert.Equal(water, await Shown());
        await Place(Water, item => item with { Live = null, PublishedAt = null });
        Assert.Empty(await Shown());
        Assert.Equal("Needs a collection", (await Row()).GetProperty("issue").GetString());
    }

    // L2-331 criteria 1, 3, 4, 7 and 9.
    [Fact]
    public async Task ADraftKeepsOneToFivePublishedOrScheduledCollections()
    {
        Guid[] six = [Water, Free, .. Enumerable.Range(0, 4).Select(_ => Guid.NewGuid())];
        foreach (var wrong in new Guid[]?[] { null, [], six, [Water, Water], [Unfinished], [Guid.NewGuid()] })
            await Refused(Choose, Draft(wrong));
        await Refused("Choose how to combine the collections.", Draft([Water], "shuffle"));
        foreach (var limit in new[] { 5, 31 }) await Refused("Show from 6 to 30 events.", Draft([Water], limit: limit));
        await Refused("Use only the fields for the chosen kind.", Draft([Water], rule: "free"));
        await Refused("Use only the fields for the chosen kind.", Draft([Water], null, null, kind: "automatic", rule: "free"));
        await Refused("Use only the fields for the chosen kind.", Draft(null, null, 20, kind: "editorial"));

        var made = await Read(admin.PostAsJsonAsync(Admin, Draft([Water, Free], null, null)));
        var id = made.GetProperty("id").GetString()!;
        var draft = made.GetProperty("draft");
        Assert.Equal(("mix", 20), (draft.GetProperty("combine").GetString(), draft.GetProperty("limit").GetInt32()));
        var row = await Row();
        Assert.Equal((2, JsonValueKind.Null), (row.GetProperty("collections").GetInt32(), row.GetProperty("issue").ValueKind));
        await Refused("The kind cannot be changed.", Draft(null, null, null, 1, "automatic", "free"), id);

        // One chosen earlier stays when it is unpublished, and goes when it is deleted.
        await Place(Water, item => item with { Live = null, PublishedAt = null });
        await Change(book => book.Collections.RemoveAll(item => item.Id == Free));
        Assert.Equal((1, "Needs a collection"), ((await Row()).GetProperty("collections").GetInt32(), (await Row()).GetProperty("issue").GetString()));
        var opened = await admin.GetFromJsonAsync<JsonElement>($"{Admin}/{id}");
        Assert.Equal([Water], opened.GetProperty("draft").GetProperty("collections").EnumerateArray().Select(x => x.GetGuid()));
        // The editor was open when the other was deleted.
        var saved = await Read(admin.PutAsJsonAsync($"{Admin}/{id}", Draft([Free, Water], "sequence", 8, 1)));
        Assert.Equal([Water], saved.GetProperty("draft").GetProperty("collections").EnumerateArray().Select(x => x.GetGuid()));
        Assert.Equal("Collections, Combine, Show up to", saved.GetProperty("history")[0].GetProperty("summary").GetString());
        await Refused(Choose, Draft([Water, Unfinished], version: 2), id);
        await Place(Water, item => item with { GoesLiveAt = Now.AddHours(1) });
        Assert.Equal(JsonValueKind.Null, (await Row()).GetProperty("issue").ValueKind);
    }

    // A replica that does not know this kind must still read every other carousel.
    [Fact]
    public async Task OtherKindsAreStoredAsBefore()
    {
        await Read(admin.PostAsJsonAsync(Admin, Draft(null, null, null, kind: "automatic", rule: "free")));
        await using var scope = site.Services.CreateAsyncScope();
        var stored = await scope.ServiceProvider.GetRequiredService<FamilyDb>().AdminDocuments.SingleAsync(doc => doc.Id == "carousels");
        foreach (var name in new[] { "Collections", "Combine", "Limit" }) Assert.DoesNotContain($"\"{name}\"", stored.Data);
    }

    // L2-331 criterion 8.
    [Fact]
    public async Task ThePreviewShowsTheOrderForTheSampleHousehold()
    {
        Rules("true");
        var see = (Guid[] chosen, string combine, int limit) => Read(admin.PostAsJsonAsync(Admin + "/preview", Draft(chosen, combine, limit)));
        var mixed = await see([Water, Free], "mix", 20);
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        var (water, free) = await Qualifying(home);
        var expected = Mixed([water, free], "mix", 20);
        Assert.Equal(expected, EventIds(mixed));
        var from = mixed.GetProperty("from");
        string[] names = ["By the Water", "Free This Week"];
        Assert.Equal(CollectionMix.Combine([water, free], "mix", 20).Select(x => names[x.From]), expected.Select(id => from.GetProperty(id).GetString()));
        var coverage = mixed.GetProperty("coverage").GetString();
        Assert.Contains($"{expected.Length} events qualify today.", coverage);
        Assert.Contains("Teens only is left out: The age range excludes a child aged 5 or 8.", coverage);
        Assert.Equal(6, EventIds(await see([Water, Free], "sequence", 6)).Length);

        // A scheduled collection takes part from its time only.
        await Place(Water, item => item with { Live = null, PublishedAt = null, GoesLiveAt = Now.AddHours(1) });
        Assert.Equal(free, EventIds(await see([Water, Free], "mix", 20)));
        var none = await see([], "mix", 20);
        Assert.Empty(EventIds(none));
        Assert.Equal("Choose a collection to see the carousel.", none.GetProperty("coverage").GetString());
    }
}
