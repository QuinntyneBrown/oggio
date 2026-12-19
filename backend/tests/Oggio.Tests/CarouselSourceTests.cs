// Acceptance Test
// Traces to: L2-412, L2-413, L2-414, L2-140, L2-143, L2-144, L2-150, L2-368
// Description: A carousel on Today fills itself from tags or from a query, and holds events, films and restaurants in turn.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public sealed class CarouselSourceTests : IAsyncLifetime
{
    private const string Admin = "https://admin.oggio.ca/api/admin/carousels";
    private const string Family = "https://oggio.ca/api/today/carousels";
    private const string Evenings = """city IN ("Toronto") AND startTime >= 17:00 AND tag IN ("Date Night", "Rainy day")""";
    // Friday 18 December 2026, 10 AM in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 18);
    // After the sample household's lunch.
    private static readonly Listing[] Swims = [.. Enumerable.Range(0, 6).Select(i => new Listing("Swim " + i,
        Now.AddHours(4 + 0.75 * i), Now.AddHours(4.5 + 0.75 * i), "Pool " + i, 43.65, -79.38, "https://example.org/" + i, 0, 0, 120, ["Swimming"], Now))];
    private static readonly Listing Jazz = Swims[0] with { Title = "Jazz night", Url = "https://example.org/jazz", Start = Now.AddHours(9), End = Now.AddHours(11), Category = "Music" };
    private static readonly Listing Tomorrow = Swims[0] with { Title = "Tomorrow market", Url = "https://example.org/market", Start = Now.AddDays(1), End = Now.AddDays(1).AddHours(1) };
    private static readonly Listing Ottawa = Swims[0] with { Title = "Ottawa skate", Url = "https://example.org/skate", Latitude = 45.4215, Longitude = -75.6972, Start = Now.AddHours(10), End = Now.AddHours(11) };

    private static readonly Film Kite = new(4101, "The Kite Makers", "G", 88, Today.AddDays(5), "/api/films/4101/poster", "Family, Adventure", "Two friends build a kite.");
    private static readonly Film Night = new(4102, "Night Shift", "18A", 112, Today.AddDays(-3), "", "Thriller", "A long night.", "CHVRS");
    private static readonly Film Old = new(4103, "Old Reel", "G", 90, Today.AddDays(-21), "", "Family", "It left the theatres.");
    private static readonly Film Unrated = new(4104, "No Rating Yet", "", 0, Today.AddDays(18), "", "Family", "Not rated in Canada yet.");
    private static readonly Film Rain = new(4105, "Rain Song", "PG", 95, Today.AddDays(-8), "", "Musical", "Songs in the rain.");

    private readonly StoredListings listings = new([.. Swims, Jazz, Tomorrow, Ottawa])
    {
        FilmFeed = new(Now.AddHours(-1), new(), [Kite, Night, Old, Unrated, Rain], FilmCatalogue.Horizon)
    };
    private readonly AdminApiTests.Site site;
    private HttpClient admin = null!;
    private Guid pasta, bangkok, draft;

    public CarouselSourceTests() =>
        site = new(extend: builder => builder.ConfigureServices(services => services.AddSingleton<IListings>(listings)));

    private static string Id(Listing item) => Verification.EventId(item);

    private static RestaurantRow Restaurant(string name, string cuisine, string area, string status) => new()
    {
        Id = Guid.NewGuid(), Slug = RestaurantRules.Slugify(name), Name = name, Cuisine = cuisine, Summary = "Somewhere to eat.", Address = "1 Main St",
        Area = area, TimeZone = "America/Toronto", PriceRange = 2, Status = status, UpdatedBy = "owner@example.org",
        FamilyDetails = "[]", DietaryOptions = "[]",
        Hours = JsonSerializer.Serialize(new[] { new OpeningPeriod(5, "09:00", "23:00") }, new JsonSerializerOptions(JsonSerializerDefaults.Web))
    };

    public async Task InitializeAsync()
    {
        site.Clock.Set(Now);
        admin = site.Browser();
        await site.SignIn(admin, "owner@example.org");
        await using (var scope = site.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
            var rows = new[]
            {
                Restaurant("Pasta Corner", "Italian", "Centretown", RestaurantRules.Published),
                Restaurant("Bangkok Table", "Thai", "Riverside", RestaurantRules.Published),
                Restaurant("Hidden Draft", "Italian", "Centretown", RestaurantRules.Draft)
            };
            db.Restaurants.AddRange(rows);
            db.RestaurantSlugs.AddRange(rows.Select(x => new RestaurantSlugRow { Slug = x.Slug, RestaurantId = x.Id }));
            await db.SaveChangesAsync();
            (pasta, bangkok, draft) = (rows[0].Id, rows[1].Id, rows[2].Id);
        }
        foreach (var item in new[] { Swims[0], Swims[1], Jazz, Tomorrow }) await Tag(TagRules.Event, Id(item), "Date Night");
        await Tag(TagRules.Event, Id(Swims[1]), "Date Night", "Rainy day");
        await Tag(TagRules.Event, Id(Ottawa), "Rainy day");
        foreach (var film in new[] { Kite, Night, Old, Unrated }) await Tag(TagRules.Film, film.Id.ToString(), "Date Night");
        await Tag(TagRules.Film, Rain.Id.ToString(), "Rainy day");
        await Tag(TagRules.Restaurant, ItemTagStore.Id(pasta), "Date Night");
        await Tag(TagRules.Restaurant, ItemTagStore.Id(bangkok), "Date Night", "Rainy day");
        await Tag(TagRules.Restaurant, ItemTagStore.Id(draft), "Date Night");
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await site.DisposeAsync();
    }

    // Events are tagged through Oggio Admin, which tells the rules that tags changed. Films and restaurants are read from the store each time.
    private async Task Tag(string kind, string id, params string[] tags)
    {
        if (kind == TagRules.Event)
        {
            var response = await admin.PutAsJsonAsync($"https://admin.oggio.ca/api/admin/tags/event/{id}", new { tags });
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return;
        }
        await using var scope = site.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ItemTagStore>().Replace(kind, id, tags, "Owner", default);
    }

    private static object Tags(string[]? tags, string? match = "any", string[]? shows = null, int? limit = 20, int version = 0, string title = "Date night") => new
    {
        kind = "tags", size = "standard", title, note = "", eventIds = Array.Empty<string>(), version, tags, match,
        shows = shows ?? ["events", "films", "restaurants"], limit
    };

    private static object Query(string? query, string[]? shows = null, int? limit = 20, int version = 0, string title = "Evenings out") => new
    {
        kind = "query", size = "standard", title, note = "", eventIds = Array.Empty<string>(), version, query, shows = shows ?? ["events"], limit
    };

    private static async Task<JsonElement> Read(Task<HttpResponseMessage> call)
    {
        var response = await call;
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {body}");
        return JsonSerializer.Deserialize<JsonElement>(body);
    }

    private async Task<string> Live(object draft)
    {
        var id = (await Read(admin.PostAsJsonAsync(Admin, draft))).GetProperty("id").GetString()!;
        await Read(admin.PostAsJsonAsync($"{Admin}/{id}/publish",
            new { version = (await admin.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("version").GetInt32() }));
        return id;
    }

    private async Task Refused(string message, object draft, string? id = null)
    {
        var response = id == null ? await admin.PostAsJsonAsync(Admin, draft) : await admin.PutAsJsonAsync($"{Admin}/{id}", draft);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
    }

    private static string[] Strings(JsonElement from, string list, string field) => !from.TryGetProperty(list, out var items) ? []
        : [.. items.EnumerateArray().Select(x => x.GetProperty(field).ValueKind == JsonValueKind.Number ? x.GetProperty(field).GetRawText() : x.GetProperty(field).GetString()!)];
    private static string[] Events(JsonElement from) => Strings(from, "events", "id");
    private static string[] Films(JsonElement from) => Strings(from, "films", "title");
    private static string[] Places(JsonElement from) => Strings(from, "restaurants", "name");

    private void Rules(string? value) =>
        site.Services.GetRequiredService<IConfiguration>()["Carousels:ApplyVisibilityRules"] = value;

    private static async Task<string[]> Picks(HttpClient home) =>
        [.. (await home.GetFromJsonAsync<JsonElement>("https://oggio.ca/api/today")).GetProperty("picks").EnumerateArray()
            .Select(x => x.GetProperty("id").GetString()!.ToLowerInvariant())];

    // L2-412 criterion 6, L2-413 criteria 3, 4 and 6, L2-150.
    [Fact]
    public async Task A_save_checks_the_tags_the_query_and_what_is_shown()
    {
        const string choose = "Choose 1 to 10 tags.", show = "Choose at least one of events, films and restaurants.", only = "Use only the fields for the chosen kind.";
        await Refused(choose, Tags([]));
        await Refused(choose, Tags(null));
        await Refused(choose, Tags(["Date Night", "date night"]));
        await Refused(choose, Tags([.. Enumerable.Range(0, 11).Select(i => "Tag " + i)]));
        await Refused(choose, Tags(["Date Night", "a,b"]));
        await Refused("Choose tags that are in use.", Tags(["Date Night", "Nobody has this"]));
        await Refused("Choose how to match the tags.", Tags(["Date Night"], "some"));
        await Refused(show, Tags(["Date Night"], shows: []));
        await Refused(show, Tags(["Date Night"], shows: ["events", "events"]));
        await Refused(show, Tags(["Date Night"], shows: ["events", "concerts"]));
        await Refused("Show from 6 to 30.", Tags(["Date Night"], limit: 5));
        await Refused("Show from 6 to 30.", Query(Evenings, limit: 31));

        await Refused("Enter a query.", Query("   "));
        await Refused("Enter a query.", Query(null));
        await Refused("Unknown field. Try title. (column 1)", Query("colour = \"red\""));
        await Refused("eligible needs a household, so a collection can’t use it. (column 1)", Query("eligible = true"));
        await Refused("FROM needs a household, so a collection can’t use it. (column 1)", Query("FROM saved"));
        await Refused("Shorten the query to 2,000 characters. (column 2001)", Query("title ~ \"" + new string('a', 2000) + "\""));
        await Refused(show, Query(Evenings, shows: []));

        // Each kind takes its own fields only.
        await Refused(only, new { kind = "tags", size = "standard", title = "Mixed up", note = "", eventIds = Array.Empty<string>(), version = 0,
            tags = new[] { "Date Night" }, match = "any", shows = new[] { "events" }, limit = 20, query = Evenings });
        await Refused(only, new { kind = "query", size = "standard", title = "Mixed up", note = "", eventIds = Array.Empty<string>(), version = 0,
            query = Evenings, shows = new[] { "events" }, limit = 20, match = "any" });
        await Refused(only, new { kind = "editorial", size = "standard", title = "Mixed up", note = "", eventIds = Array.Empty<string>(), version = 0,
            shows = new[] { "events" } });
        await Refused(only, new { kind = "automatic", size = "standard", title = "Mixed up", note = "", rule = "free", eventIds = Array.Empty<string>(), version = 0,
            tags = new[] { "Date Night" } });
        Assert.Empty((await admin.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("rows").EnumerateArray());
    }

    // L2-412 criteria 1, 6, 7 and 9, L2-413 criterion 10.
    [Fact]
    public async Task A_carousel_keeps_its_tags_and_says_when_none_is_in_use()
    {
        var made = await Read(admin.PostAsJsonAsync(Admin, Tags(["  date   night ", "Rainy day"], match: null, shows: null, limit: null)));
        var id = made.GetProperty("id").GetString()!;
        var draft = made.GetProperty("draft");
        Assert.Equal("tags", draft.GetProperty("kind").GetString());
        Assert.Equal(["date night", "Rainy day"], draft.GetProperty("tags").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal("any", draft.GetProperty("match").GetString());
        Assert.Equal(["events", "films", "restaurants"], draft.GetProperty("shows").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(20, draft.GetProperty("limit").GetInt32());
        Assert.False(draft.TryGetProperty("query", out _));
        Assert.False(draft.TryGetProperty("collections", out _));

        var row = (await admin.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("rows")[0];
        Assert.Equal("tags", row.GetProperty("kind").GetString());
        Assert.Equal(["date night", "Rainy day"], row.GetProperty("tags").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(JsonValueKind.Null, row.GetProperty("issue").ValueKind);

        // The kind stays, and a change is named in the history.
        await Refused("The kind cannot be changed.", Query(Evenings, version: 1), id);
        var changed = await Read(admin.PutAsJsonAsync($"{Admin}/{id}", Tags(["Rainy day"], "all", ["films"], 12, 1)));
        Assert.Equal("Tags, Match, Show, Show up to", changed.GetProperty("history")[0].GetProperty("summary").GetString());

        // Nothing carries the tag any more. It stays, the row says so, and another unused tag cannot join it.
        await Tag(TagRules.Event, Id(Swims[1]), "Date Night");
        await Tag(TagRules.Event, Id(Ottawa));
        await Tag(TagRules.Film, Rain.Id.ToString());
        await Tag(TagRules.Restaurant, ItemTagStore.Id(bangkok), "Date Night");
        Assert.Equal("Needs a tag", (await admin.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("rows")[0].GetProperty("issue").GetString());
        await Read(admin.PutAsJsonAsync($"{Admin}/{id}", Tags(["Rainy day"], "any", ["films"], 12, 2)));
        await Refused("Choose tags that are in use.", Tags(["Rainy day", "Also unused"], "any", ["films"], 12, 3), id);

        var query = await Read(admin.PostAsJsonAsync(Admin, Query("  " + Evenings + "  ")));
        Assert.Equal(Evenings, query.GetProperty("draft").GetProperty("query").GetString());
        Assert.Equal(["events"], query.GetProperty("draft").GetProperty("shows").EnumerateArray().Select(x => x.GetString()));
        var listed = (await admin.GetFromJsonAsync<JsonElement>(Admin)).GetProperty("rows")[1];
        Assert.Equal("query", listed.GetProperty("kind").GetString());
        Assert.False(listed.TryGetProperty("tags", out _));
        Assert.DoesNotContain("startTime", listed.GetRawText());
    }

    // L2-414 criteria 1 to 6 and 12, L2-412 criterion 10.
    [Fact]
    public async Task Today_holds_events_films_and_restaurants_in_turn()
    {
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        await Live(Tags(["date night"], limit: 6));
        var answer = await home.GetStringAsync(Family);
        var list = JsonSerializer.Deserialize<JsonElement>(answer);
        var carousel = list.GetProperty("carousels")[0];
        Assert.Equal("Date night", carousel.GetProperty("title").GetString());
        // By date, start time and ID; soonest opening first; by name. One that is too old, unrated or a draft never shows.
        Assert.Equal([Id(Swims[0]), Id(Swims[1]), Id(Jazz), Id(Tomorrow)], Events(carousel));
        Assert.Equal(["Night Shift", "The Kite Makers"], Films(carousel));
        Assert.Equal(["Bangkok Table", "Pasta Corner"], Places(carousel));
        Assert.Equal(8, carousel.GetProperty("count").GetInt32());
        Assert.Equal(4, list.GetProperty("total").GetInt32());

        var film = carousel.GetProperty("films")[1];
        Assert.Equal(["certificate", "genres", "id", "overview", "poster", "release", "runtime", "title", "vibes"], film.EnumerateObject().Select(x => x.Name).Order());
        // A film always carries Culture for Today's vibe chips (L2-415 criterion 3).
        Assert.Equal(["culture"], film.GetProperty("vibes").EnumerateArray().Select(v => v.GetString()));
        Assert.Equal((4101, "G", 88, "2026-12-23", "/api/films/4101/poster"), (film.GetProperty("id").GetInt32(), film.GetProperty("certificate").GetString(),
            film.GetProperty("runtime").GetInt32(), film.GetProperty("release").GetString(), film.GetProperty("poster").GetString()));
        var place = carousel.GetProperty("restaurants")[1];
        Assert.Equal(("pasta-corner", "Italian", "Centretown", 2, true), (place.GetProperty("slug").GetString(), place.GetProperty("cuisine").GetString(),
            place.GetProperty("area").GetString(), place.GetProperty("priceRange").GetInt32(), place.GetProperty("openNow").GetBoolean()));
        // Nothing staff-only reaches a family.
        foreach (var secret in new[] { "date night", "Date Night", "\"tags\"", "\"match\"", "\"kind\"", "\"status\"", "\"shows\"", "CHVRS", pasta.ToString() })
            Assert.DoesNotContain(secret, answer);
        Assert.Equal(answer, await home.GetStringAsync(Family));

        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/date-night");
        Assert.Equal(8, page.GetProperty("count").GetInt32());
        Assert.Equal(4, Events(page).Length);

        // A carousel of another kind never has the two lists.
        await Live(new { kind = "automatic", size = "standard", title = "Free today", note = "", rule = "free", eventIds = Array.Empty<string>(), version = 0 });
        var other = (await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels")[1];
        Assert.False(other.TryGetProperty("films", out _));
        Assert.False(other.TryGetProperty("restaurants", out _));
    }

    // L2-414 criterion 5: Today returns the first 10 of the combined order, and the page all of them.
    [Fact]
    public async Task Today_returns_the_first_ten_in_turn()
    {
        foreach (var item in Swims) await Tag(TagRules.Event, Id(item), "Date Night");
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        await Live(Tags(["Date Night"]));
        var carousel = (await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels")[0];
        // Eight events, two films and two restaurants: after two rounds only events are left.
        Assert.Equal(12, carousel.GetProperty("count").GetInt32());
        Assert.Equal((6, 2, 2), (Events(carousel).Length, Films(carousel).Length, Places(carousel).Length));
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/date-night");
        Assert.Equal((8, 2, 2), (Events(page).Length, Films(page).Length, Places(page).Length));
    }

    // L2-412 criterion 3 and 4.
    [Fact]
    public async Task Match_and_show_narrow_what_the_tags_choose()
    {
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        var id = await Live(Tags(["Date Night", "Rainy day"]));
        async Task<JsonElement> Page() => await home.GetFromJsonAsync<JsonElement>(Family + "/date-night");
        var any = await Page();
        Assert.Equal([Id(Swims[0]), Id(Swims[1]), Id(Jazz), Id(Ottawa), Id(Tomorrow)], Events(any));
        Assert.Equal(["Rain Song", "Night Shift", "The Kite Makers"], Films(any));

        await Read(admin.PutAsJsonAsync($"{Admin}/{id}", Tags(["Date Night", "Rainy day"], "all", version: 1)));
        var all = await Page();
        Assert.Equal([Id(Swims[1])], Events(all));
        Assert.Empty(Films(all));
        Assert.Equal(["Bangkok Table"], Places(all));

        await Read(admin.PutAsJsonAsync($"{Admin}/{id}", Tags(["Date Night", "Rainy day"], "any", ["restaurants", "films"], version: 2)));
        var some = await Page();
        Assert.False(some.TryGetProperty("events", out var events) && events.GetArrayLength() > 0);
        Assert.Equal(5, some.GetProperty("count").GetInt32());
    }

    // L2-413 criteria 7 and 8.
    [Theory]
    [InlineData("""city IN ("Toronto") AND startTime >= 17:00 AND tag IN ("Date Night", "Rainy day")""", "Jazz night", "", "")]
    [InlineData("""tag = "Rainy day" """, "Swim 1,Ottawa skate", "Rain Song", "Bangkok Table")]
    [InlineData("""title ~ "kite" OR category = "Italian" """, "", "The Kite Makers", "Pasta Corner")]
    [InlineData("""category = "Adventure" OR city = "Riverside" """, "", "The Kite Makers", "Bangkok Table")]
    [InlineData("""date > 2026-12-18 AND tag != null""", "Tomorrow market", "The Kite Makers", "")]
    [InlineData("""NOT startTime >= 17:00 AND tag = "Date Night" """, "Swim 0,Swim 1,Tomorrow market", "Night Shift,The Kite Makers", "Bangkok Table,Pasta Corner")]
    [InlineData("""venue = null AND tag != null""", "", "Rain Song,Night Shift,The Kite Makers", "Bangkok Table,Pasta Corner")]
    public async Task A_query_reads_each_kind_by_the_facts_it_has(string query, string events, string films, string places)
    {
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        await Live(Query(query, ["events", "films", "restaurants"]));
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/evenings-out");
        static string[] Names(string list) => list.Length == 0 ? [] : list.Split(',');
        Assert.Equal(Names(events), Strings(page, "events", "title"));
        Assert.Equal(Names(films), Films(page));
        Assert.Equal(Names(places), Places(page));
        Assert.DoesNotContain("startTime", page.GetRawText());
    }

    // L2-414 criteria 1, 2, 4 and 7, L2-368.
    [Fact]
    public async Task With_the_visibility_rules_on_a_household_sees_what_suits_it_today()
    {
        foreach (var item in Swims) await Tag(TagRules.Event, Id(item), "Date Night");
        Rules("true");
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        await Live(Tags(["Date Night"], limit: 6));
        await Live(Tags(["Rainy day"], shows: ["films", "restaurants"], title: "Rainy days"));
        var picks = await Picks(home);
        // Today's events that suit the household and are not its picks. Tomorrow's is not on today.
        var events = Swims.Select(Id).Except(picks).ToArray();
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/date-night");
        // A film for adults is above what children of 5 and 8 may see. The first six of the combined order are kept.
        Assert.Equal(["The Kite Makers"], Films(page));
        Assert.Equal(["Bangkok Table", "Pasta Corner"], Places(page));
        Assert.Equal(events.Take(3), Events(page).Except([Id(Jazz)]));
        Assert.Equal(6, page.GetProperty("count").GetInt32());
        Assert.DoesNotContain(Id(Tomorrow), Events(page));

        // One film and one restaurant are fewer than three.
        var list = await home.GetFromJsonAsync<JsonElement>(Family);
        Assert.Equal(["Date night"], list.GetProperty("carousels").EnumerateArray().Select(x => x.GetProperty("title").GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await home.GetAsync(Family + "/rainy-days")).StatusCode);
        Rules("false");
        Assert.Equal(["Rain Song"], Films(await home.GetFromJsonAsync<JsonElement>(Family + "/rainy-days")));
    }

    // L2-414 criterion 2: a household that turned films off gets none, whatever the rules.
    [Fact]
    public async Task A_household_that_turned_films_off_gets_no_film()
    {
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        await Live(Tags(["Date Night"]));
        (await home.PutAsJsonAsync("https://oggio.ca/api/personalisation", new
        {
            mode = "mix", level = new Dictionary<string, string> { ["films"] = "never" }, only = Array.Empty<string>(), priceMax = (int?)null,
            timesOfDay = new[] { "morning", "afternoon", "evening" }, setting = "any", discovery = "balanced", travel = (int?)null
        })).EnsureSuccessStatusCode();
        var page = await home.GetFromJsonAsync<JsonElement>(Family + "/date-night");
        Assert.Empty(Films(page));
        Assert.Equal(["Bangkok Table", "Pasta Corner"], Places(page));
        Assert.Equal(6, page.GetProperty("count").GetInt32());
    }

    // L2-414 criterion 2 and L2-412 criterion 7.
    [Fact]
    public async Task A_carousel_with_nothing_to_show_is_left_out()
    {
        using var home = await AdminCarouselPublishTests.Household(site, sample: true);
        await Live(Tags(["Date Night"], shows: ["films"]));
        Assert.Single((await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").EnumerateArray());
        // The film feed is switched off, so there is no film to show.
        listings.FilmFeed = listings.FilmFeed! with { Settings = new(Enabled: false) };
        Assert.Empty((await home.GetFromJsonAsync<JsonElement>(Family)).GetProperty("carousels").EnumerateArray());
        listings.FilmFeed = null;
        Assert.Equal(HttpStatusCode.NotFound, (await home.GetAsync(Family + "/date-night")).StatusCode);
    }

    // L2-412 criterion 8, L2-413 criteria 4 and 9.
    [Fact]
    public async Task The_preview_shows_the_cards_in_turn_and_counts_each_kind()
    {
        var tags = await Read(admin.PostAsJsonAsync(Admin + "/preview", Tags(["Date Night"])));
        Assert.Equal("4 events, 2 films and 2 restaurants carry this tag.", tags.GetProperty("coverage").GetString());
        var items = tags.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(["event", "film", "restaurant", "event", "film", "restaurant", "event", "event"], items.Select(x => x.GetProperty("kind").GetString()));
        Assert.Equal(["Swim 0", "Night Shift", "Bangkok Table", "Swim 1", "The Kite Makers", "Pasta Corner", "Jazz night", "Tomorrow market"],
            items.Select(x => x.GetProperty("title").GetString()));
        Assert.Equal("18A · 1h 52m · In theatres", items[1].GetProperty("line").GetString());
        Assert.Equal("G · 1h 28m · Opens Wed, Dec 23", items[4].GetProperty("line").GetString());
        Assert.Equal("Thai · Riverside · $$", items[2].GetProperty("line").GetString());
        Assert.Equal("/api/films/4101/poster", items[4].GetProperty("picture").GetString());
        Assert.Equal([Id(Swims[0]), Id(Swims[1]), Id(Jazz), Id(Tomorrow)], Events(tags));

        var two = await Read(admin.PostAsJsonAsync(Admin + "/preview", Tags(["Date Night", "Rainy day"], "all", ["events", "restaurants"])));
        Assert.Equal("1 event and 1 restaurant carry these tags.", two.GetProperty("coverage").GetString());
        var none = await Read(admin.PostAsJsonAsync(Admin + "/preview", Tags([])));
        Assert.Equal("Choose a tag to see the carousel.", none.GetProperty("coverage").GetString());
        Assert.Empty(none.GetProperty("items").EnumerateArray());

        var query = await Read(admin.PostAsJsonAsync(Admin + "/preview", Query(Evenings, ["events", "restaurants"])));
        Assert.Equal("1 event and 0 restaurants match.", query.GetProperty("coverage").GetString());
        var wrong = await Read(admin.PostAsJsonAsync(Admin + "/preview", Query("colour = \"red\"")));
        Assert.Equal("Fix the query to see the carousel.", wrong.GetProperty("coverage").GetString());
        var blank = await Read(admin.PostAsJsonAsync(Admin + "/preview", Query("")));
        Assert.Equal("Enter a query to see the carousel.", blank.GetProperty("coverage").GetString());

        // With the rules on, the events are the sample household's and the line says so.
        Rules("true");
        var sample = await Read(admin.PostAsJsonAsync(Admin + "/preview", Tags(["Date Night"])));
        Assert.StartsWith("Fictional Toronto household", sample.GetProperty("coverage").GetString());
        Assert.DoesNotContain(Id(Tomorrow), Events(sample));
        Assert.DoesNotContain("Night Shift", sample.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("title").GetString()));
    }

    // L2-414 criterion 4.
    [Theory]
    [InlineData(3, 1, 2, 30, 3, 1, 2)]
    [InlineData(3, 1, 2, 4, 2, 1, 1)]
    [InlineData(8, 2, 2, 10, 6, 2, 2)]
    [InlineData(0, 5, 1, 3, 0, 2, 1)]
    [InlineData(2, 0, 0, 6, 2, 0, 0)]
    [InlineData(4, 4, 4, 0, 0, 0, 0)]
    public void One_of_each_is_taken_in_turn(int events, int films, int restaurants, int limit, int keptEvents, int keptFilms, int keptRestaurants) =>
        Assert.Equal((keptEvents, keptFilms, keptRestaurants), CarouselTurns.Share(events, films, restaurants, limit));

    // L2-413 criterion 8: a film or a restaurant has only some of an event's facts.
    [Fact]
    public void A_fact_an_item_lacks_matches_only_a_test_for_none()
    {
        var film = new CollectionCandidate("4101", "The Kite Makers", "", "", "", [], null, "2026-12-23", "", null, 0, 0, null, false)
        {
            Tags = ["Date Night"], Categories = ["Family", "Adventure"], Lacks = ["venue", "organiser", "city", "startTime", "age", "minAge", "maxAge", "activity", "price", "score", "verified"]
        };
        bool Matches(string rule) => CollectionRule.Parse(rule).Matches(film, "2026-12-18");
        Assert.True(Matches("title ~ \"kite\""));
        Assert.True(Matches("category = \"Adventure\""));
        Assert.True(Matches("date >= today"));
        Assert.True(Matches("tag IN (\"date night\")"));
        Assert.True(Matches("price = null"));
        Assert.False(Matches("price = 0"));
        Assert.False(Matches("price != 0"));
        Assert.False(Matches("startTime >= 17:00"));
        Assert.False(Matches("age = 0"));
        Assert.False(Matches("verified = false"));
        Assert.True(Matches("NOT startTime >= 17:00"));
        Assert.False(Matches("city = \"Toronto\""));
    }
}
