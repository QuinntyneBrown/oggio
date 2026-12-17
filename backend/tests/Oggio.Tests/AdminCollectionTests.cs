// Acceptance Test
// Traces to: L2-325, L2-326, L2-329, L2-341
// Description: An admin makes a collection from a name, finds it in the list, and never gets an address another collection has used.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class AdminCollectionTests : IAsyncLifetime
{
    private const string Path = "/api/admin/collections";
    // Pages read the stored inventory, which the plain fake leaves empty.
    private sealed class Stored(Listing[] data) : FakeListings(data), IListings
    {
        private readonly EventInventory inventory = new(data, []) { Upcoming = new([.. data.Select(item => new KnownEvent(item, item.Start))]) };
        Task<EventInventory> IListings.ReadInventory(CancellationToken token) => Task.FromResult(inventory);
    }

    private readonly AdminApiTests.Site site = new(extend: builder => builder.UseSetting("Collections:Enabled", "true")
        .ConfigureServices(services =>
        {
            var plain = (FakeListings)services.Last(service => service.ServiceType == typeof(IListings)).ImplementationInstance!;
            services.AddSingleton<IListings>(new Stored(plain.Read(default).Result));
        }));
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

    private Task<HttpResponseMessage> Create(string? name) => admin.PostAsJsonAsync(Path, new { name });

    private async Task<JsonElement> Created(string name)
    {
        var response = await Create(name);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement[]> Rows() =>
        [.. (await admin.GetFromJsonAsync<JsonElement>(Path)).GetProperty("rows").EnumerateArray()];

    private async Task<CollectionBook> Book(Action<CollectionBook>? change = null)
    {
        await using var scope = site.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == "collections");
        var book = JsonSerializer.Deserialize<CollectionBook>(row.Data)!;
        if (change == null) return book;
        change(book);
        row.Data = JsonSerializer.Serialize(book);
        row.Version = Guid.NewGuid();
        await db.SaveChangesAsync();
        return book;
    }

    private static async Task Refused(HttpResponseMessage response, HttpStatusCode status, string detail)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(detail, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task ThereAreNoCollectionsBeforeTheFirst() => Assert.Empty(await Rows());

    [Fact]
    public async Task ANameMakesADraftWithItsAddressAndTwoSections()
    {
        var made = await Created("  Été à la plage & more!  ");
        Assert.Equal("ete-a-la-plage-more", made.GetProperty("slug").GetString());
        var id = made.GetProperty("id").GetGuid();

        var row = Assert.Single(await Rows());
        Assert.Equal(id, row.GetProperty("id").GetGuid());
        Assert.Equal("Été à la plage & more!", row.GetProperty("name").GetString());
        Assert.Equal("draft", row.GetProperty("status").GetString());
        Assert.Equal("", row.GetProperty("tagline").GetString());
        Assert.Equal(0, row.GetProperty("events").GetInt32());
        Assert.Equal("picked", row.GetProperty("mode").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("subscribers").ValueKind);
        Assert.Equal(JsonValueKind.Null, row.GetProperty("hero").ValueKind);
        Assert.Equal("Test Editor", row.GetProperty("editedBy").GetString());
        Assert.Equal(site.Clock.GetUtcNow(), row.GetProperty("editedAt").GetDateTimeOffset());

        var stored = Assert.Single((await Book()).Collections);
        Assert.Null(stored.Live);
        Assert.Equal(("carousel", "Everything in this collection", "self", 30),
            (stored.Draft.Sections[0].Kind, stored.Draft.Sections[0].Title, stored.Draft.Sections[0].Source, stored.Draft.Sections[0].Limit));
        Assert.Equal(("signup", "Get updates", "We’ll email you when new events are added."),
            (stored.Draft.Sections[1].Kind, stored.Draft.Sections[1].Heading, stored.Draft.Sections[1].Text));
        Assert.Equal(2, stored.Draft.Sections.Length);
        Assert.Equal(("Created", "Test Editor"), (Assert.Single(stored.History).Summary, stored.History[0].Actor));
        // Only an admin sees a draft.
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("https://oggio.ca/api/collections/ete-a-la-plage-more")).StatusCode);
    }

    [Fact]
    public async Task OneCollectionOpensByItsId()
    {
        var made = await Created("Rainy Day Rescues");
        var opened = await admin.GetFromJsonAsync<JsonElement>(Path + "/" + made.GetProperty("id").GetGuid());
        Assert.Equal("Rainy Day Rescues", opened.GetProperty("name").GetString());
        Assert.Equal("rainy-day-rescues", opened.GetProperty("slug").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync(Path + "/" + Guid.NewGuid())).StatusCode);
    }

    [Theory]
    [InlineData("Ice -- cream", "ice-cream")]
    [InlineData("Straße 9", "stra-e-9")]
    [InlineData("A sixty character address stops here and does not go on past it", "a-sixty-character-address-stops-here-and-does-not-go-on-past")]
    public void AnAddressKeepsOnlyPlainLettersDigitsAndSingleHyphens(string name, string slug) =>
        Assert.Equal(slug, CollectionSlugs.From(name));

    [Theory]
    [InlineData(null, "Enter a name.")]
    [InlineData("   ", "Enter a name.")]
    [InlineData("A!", "Use at least 3 letters or numbers.")]
    [InlineData("夏祭り", "Use at least 3 letters or numbers.")]
    [InlineData("A name that goes on for much longer than sixty characters will", "Use up to 60 characters.")]
    public async Task ANameThatCannotBeUsedIsRefused(string? name, string detail)
    {
        await Refused(await Create(name), HttpStatusCode.BadRequest, detail);
        Assert.Empty(await Rows());
    }

    [Fact]
    public async Task AnAddressIsNeverGivenTwiceEvenAfterItsCollectionIsGone()
    {
        await Created("Little Ones");
        const string taken = "oggio.ca/c/little-ones is taken. Choose another name.";
        await Refused(await Create("little ones!"), HttpStatusCode.Conflict, taken);
        Assert.Single(await Rows());

        await Book(book => { book.Collections.Clear(); book.Slugs["little-ones"] = null; });
        await Refused(await Create("Little Ones"), HttpStatusCode.Conflict, taken);
    }

    [Fact]
    public async Task TheLatestEditComesFirstAndAPublishedRowKeepsItsLiveAddress()
    {
        await Created("Free This Summer");
        site.Clock.Advance(TimeSpan.FromMinutes(5));
        await Created("Dinosaur Days");
        Assert.Equal(["Dinosaur Days", "Free This Summer"], (await Rows()).Select(row => row.GetProperty("name").GetString()));

        var live = site.Clock.GetUtcNow().AddDays(2);
        await Book(book =>
        {
            var free = book.Collections[0];
            book.Collections[0] = free with { Live = free.Draft, Draft = free.Draft with { Slug = "free-summer" } };
            book.Collections[1] = book.Collections[1] with { GoesLiveAt = live };
        });
        var rows = await Rows();
        Assert.Equal(("scheduled", live), (rows[0].GetProperty("status").GetString(), rows[0].GetProperty("goesLiveAt").GetDateTimeOffset()));
        // Families still reach it at the old address until the change is published.
        Assert.Equal(("published", "free-this-summer"), (rows[1].GetProperty("status").GetString(), rows[1].GetProperty("slug").GetString()));
    }

    [Fact]
    public async Task TheCountIsTheEventsThePageWouldShow()
    {
        await Created("Swimming Lessons");
        var events = (await admin.GetFromJsonAsync<JsonElement>("/api/admin/events")).GetProperty("events").EnumerateArray()
            .ToDictionary(item => item.GetProperty("title").GetString()!, item => item.GetProperty("id").GetString()!);
        await Book(book => book.Collections[0] = book.Collections[0] with
        {
            Draft = book.Collections[0].Draft with { Events = new("picked", [events["Swimming"], events["Music"], "gone"]) }
        });
        async Task<int> Count() => Assert.Single(await Rows()).GetProperty("events").GetInt32();

        async Task<string> Upload(string id)
        {
            var gallery = $"/api/admin/events/{id}/images";
            return $"{gallery}/{(await AdminApiTests.Upload(admin, gallery)).Images[0].Id}/alt";
        }
        var music = await Upload(events["Music"]);
        var swimming = await Upload(events["Swimming"]);
        // A picture nobody has described cannot show.
        Assert.Equal(0, await Count());
        foreach (var photo in new[] { music, swimming })
            (await admin.PutAsJsonAsync(photo, new { alt = "Children in a pool" })).EnsureSuccessStatusCode();
        // Music is not published.
        Assert.Equal(1, await Count());

        // Swimming starts in three hours and lasts one.
        site.Clock.Advance(TimeSpan.FromHours(3.5));
        Assert.Equal(1, await Count());
        site.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(0, await Count());
    }

    [Fact]
    public async Task TwoCollectionsMadeAtOnceAreBothKept()
    {
        var made = await Task.WhenAll(Created("First one"), Created("Second one"));
        Assert.Equal(2, made.Length);
        Assert.Equal(2, (await Rows()).Length);
    }

    [Fact]
    public async Task OnlySignedInAdminsReachCollectionsAndOnlyOnTheAdminSite()
    {
        using var visitor = site.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PostAsJsonAsync(Path, new { name = "Mine" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("https://oggio.ca" + Path)).StatusCode);
        Assert.True((await admin.GetAsync(Path)).Headers.CacheControl?.NoStore);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Path, new { name = "Mine", status = "published" })).StatusCode);
        admin.DefaultRequestHeaders.Add("Origin", "https://oggio.ca");
        Assert.Equal(HttpStatusCode.Forbidden, (await Create("Mine")).StatusCode);
    }

    [Fact]
    public async Task TheSessionSaysWhetherCollectionsAreOn()
    {
        Assert.True((await admin.GetFromJsonAsync<JsonElement>("/api/admin/session")).GetProperty("collections").GetBoolean());
        await using var off = new AdminApiTests.Site();
        using var browser = off.Browser();
        Assert.False((await browser.GetFromJsonAsync<JsonElement>("/api/admin/session")).GetProperty("collections").GetBoolean());
    }
}
