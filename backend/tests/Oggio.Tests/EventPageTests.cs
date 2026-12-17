// Acceptance Test
// Traces to: L2-293, L2-294, L2-298, L2-301
// Description: Every event has one public address. Its short ID finds it for anyone, and a finished event stays for 30 days.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class EventPageTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);
    private const string Library = "https://library.example.org/feed";
    private static readonly Registry Sources = new([new("Toronto", "ical", new(Library), "America/Toronto", true, "https://example.org/terms", [])]);
    private readonly Clock clock = new(Now);
    private readonly CalendarCacheTests.Reads reads = new();
    private readonly string file = Path.Combine(Path.GetTempPath(), $"oggio-event-{Guid.NewGuid():N}.db");
    private WebApplicationFactory<Program> app = null!;
    private HttpClient visitor = null!;

    private sealed record Position(double Latitude, double Longitude);
    private sealed record Page(string Id, string Slug, string Title, DateTimeOffset Start, DateTimeOffset? End, string TimeZone,
        string Venue, decimal? Price, string? Url, string? Category, string? Area, Position Position, string? Status,
        DateTimeOffset? CheckedAt);

    private static Listing Event(string title, DateTimeOffset start, string venue = "Hall", decimal? price = 0) =>
        new(title, start, start.AddHours(2), venue, 43.65, -79.38, "https://example.org/" + Uri.EscapeDataString(title),
            price, 0, 120, [], null, Category: "Stories");

    private FamilyDb Database() => new(new DbContextOptionsBuilder<FamilyDb>()
        .UseSqlite($"Data Source={file};Pooling=False").AddInterceptors(reads, TestDatabase.NoDiskSync).Options);

    public Task InitializeAsync()
    {
        TestDatabase.Create(file);
        app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Testing").UseWebRoot(Path.Combine(AppContext.BaseDirectory, "public"))
            .ConfigureServices(services =>
            {
                services.AddScoped(_ => Database());
                services.AddSingleton<TimeProvider>(clock);
                services.AddSingleton(Sources);
            }));
        visitor = app.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        visitor.Dispose();
        await app.DisposeAsync();
        File.Delete(file);
    }

    private async Task Save(params Listing[] listings)
    {
        await using var db = Database();
        using var index = new PublicCalendarIndex(clock, Sources);
        await new FeedStore(db, index).Put(new(Library, clock.GetUtcNow(), null, null, listings), default);
    }

    private static string Short(Listing item) => Verification.EventId(item)[..16];
    private Task<HttpResponseMessage> Get(Listing item) => visitor.GetAsync("/api/events/" + Short(item));
    private async Task<Page> Read(Listing item) => (await visitor.GetFromJsonAsync<Page>("/api/events/" + Short(item)))!;

    // L2-293 criterion 1.
    [Theory]
    [InlineData("Animal tales storytime", "Rockcliffe Park branch", "animal-tales-storytime-rockcliffe-park-branch")]
    [InlineData("Montréal Jazz: Kids’ Day!", "Café  Hall", "montreal-jazz-kids-day-cafe-hall")]
    [InlineData("  ***  ", "Hall", "hall")]
    [InlineData("<script>alert(1)</script>", "A/B", "script-alert-1-script-a-b")]
    public void SlugIsPlainWordsThenTheShortId(string title, string venue, string words)
    {
        var id = new string('a', 48) + "0123456789abcdef";
        Assert.Equal($"{words}-{id[..16]}", EventAddress.Slug(title, venue, id));
    }

    [Fact]
    public void SlugKeepsAtMostEightyCharactersOfWordsAndOnlyItsIdFindsTheEvent()
    {
        var id = "0123456789abcdef" + new string('0', 48);
        var slug = EventAddress.Slug(new string('x', 70) + " and more words", "A very long venue name", id);
        var words = slug[..^17];
        Assert.InRange(words.Length, 1, 80);
        Assert.False(words.EndsWith('-'));
        Assert.Equal(id[..16], EventAddress.Id(slug));
        Assert.Equal(id[..16], EventAddress.Id("anything-at-all-" + id[..16]));
        Assert.Equal(id[..16], EventAddress.Id(id[..16]));
        Assert.Null(EventAddress.Id("no-id-here"));
        Assert.Null(EventAddress.Id("upper-0123456789ABCDEF"));
        Assert.Null(EventAddress.Id("short-0123456789abcde"));
    }

    // L2-293 criterion 2, L2-301 criterion 1.
    [Fact]
    public async Task AnyoneReadsAnEventsPublicFactsByItsShortId()
    {
        var story = Event("Animal tales storytime", Now.AddDays(1), "Rockcliffe Park branch");
        await Save(story, Event("Other", Now.AddDays(2)));

        var response = await Get(story);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal((true, TimeSpan.FromMinutes(1)), (response.Headers.CacheControl!.Public, response.Headers.CacheControl.MaxAge));
        Assert.NotNull(response.Headers.ETag);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        var page = (await response.Content.ReadFromJsonAsync<Page>())!;
        Assert.Equal(Short(story), page.Id);
        Assert.Equal("animal-tales-storytime-rockcliffe-park-branch-" + Short(story), page.Slug);
        Assert.Equal(("Animal tales storytime", "Rockcliffe Park branch", 0m, story.Url, "Stories"),
            (page.Title, page.Venue, page.Price, page.Url, page.Category));
        Assert.Equal((story.Start, story.End), (page.Start.ToUniversalTime(), page.End!.Value.ToUniversalTime()));
        Assert.Equal(("America/Toronto", "Greater Toronto"), (page.TimeZone, page.Area));
        Assert.Equal(TimeSpan.FromHours(-5), page.Start.Offset);
        Assert.Equal((43.65, -79.38), (page.Position.Latitude, page.Position.Longitude));
        Assert.Null(page.Status);
        Assert.NotNull(page.CheckedAt);

        using var again = new HttpRequestMessage(HttpMethod.Get, "/api/events/" + Short(story));
        again.Headers.IfNoneMatch.Add(response.Headers.ETag!);
        Assert.Equal(HttpStatusCode.NotModified, (await visitor.SendAsync(again)).StatusCode);
    }

    [Fact]
    public async Task WhatOggioDoesNotHoldIsLeftOutOfTheAnswer()
    {
        var bare = Event("Bare", Now.AddDays(1), price: null) with { Category = null, UnknownEnd = true };
        await Save(bare);
        using var json = JsonDocument.Parse(await visitor.GetStringAsync("/api/events/" + Short(bare)));
        foreach (var absent in new[] { "end", "price", "category", "status", "details", "photos", "score", "otherDates", "related" })
            Assert.False(json.RootElement.TryGetProperty(absent, out _), absent);
    }

    // L2-293 criterion 4.
    [Theory]
    [InlineData("0000000000000000")]
    [InlineData("not-an-id")]
    [InlineData("0123456789ABCDEF")]
    [InlineData("0123456789abcdef0")]
    public async Task UnknownAndMalformedIdsAnswerTheSameNotFound(string id)
    {
        await Save(Event("Known", Now.AddDays(1)));
        var response = await visitor.GetAsync("/api/events/" + id);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var unknown = await visitor.GetAsync("/api/events/ffffffffffffffff");
        static async Task<string?> Title(HttpResponseMessage answer) =>
            (await answer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString();
        Assert.Equal(await Title(unknown), await Title(response));
        Assert.Equal(unknown.Content.Headers.ContentLength > 0, response.Content.Headers.ContentLength > 0);
    }

    // L2-301 criterion 2.
    [Fact]
    public async Task AWarmEventIsAnsweredFromMemory()
    {
        var story = Event("Animal tales storytime", Now.AddDays(1));
        await Save(story);
        await Read(story);
        reads.Count = 0;
        for (var i = 0; i < 20; i++) await Read(story);
        Assert.Equal(0, reads.Count);
    }

    // L2-298 criterion 3 and 4.
    [Fact]
    public async Task AFinishedEventKeepsItsPageForThirtyDays()
    {
        var story = Event("Animal tales storytime", Now.AddDays(1));
        await Save(story);
        Assert.Null((await Read(story)).Status);

        clock.Advance(TimeSpan.FromDays(2));
        Assert.Equal("past", (await Read(story)).Status);

        clock.Advance(TimeSpan.FromDays(28));
        Assert.Equal("past", (await Read(story)).Status);

        clock.Advance(TimeSpan.FromDays(3));
        Assert.Equal(HttpStatusCode.NotFound, (await Get(story)).StatusCode);
    }

    // L2-298 criterion 6.
    [Fact]
    public async Task AnEventThatLeavesItsSourceIsKeptAsFinishedThenErased()
    {
        var gone = Event("Withdrawn", Now.AddDays(5));
        var stays = Event("Stays", Now.AddDays(5));
        await Save(gone, stays);
        Assert.Null((await Read(gone)).Status);

        clock.Advance(TimeSpan.FromHours(1));
        await Save(stays);
        clock.Advance(TimeSpan.FromMinutes(2));
        var page = await Read(gone);
        Assert.Equal(("Withdrawn", "past"), (page.Title, page.Status));
        Assert.Null((await Read(stays)).Status);

        clock.Advance(TimeSpan.FromDays(31));
        Assert.Equal(HttpStatusCode.NotFound, (await Get(gone)).StatusCode);
        await Save(stays);
        await using var db = Database();
        Assert.Empty(await db.KeptEvents.ToListAsync());
    }

    // L2-293 criterion 5.
    [Fact]
    public async Task ARetitledEventIsANewEventAndTheOldAddressReadsAsFinished()
    {
        var before = Event("Storytime", Now.AddDays(1));
        await Save(before);
        clock.Advance(TimeSpan.FromMinutes(5));
        var after = before with { Title = "Storytime with puppets" };
        await Save(after);
        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.NotEqual(Short(before), Short(after));
        Assert.Null((await Read(after)).Status);
        Assert.Equal("past", (await Read(before)).Status);
    }

    // L2-294 criteria 4, 8 and 10.
    [Fact]
    public async Task OtherSessionsAndNearbyEventsOfTheSameKindAreListedWithTheirAddresses()
    {
        var story = Event("Animal tales storytime", Now.AddDays(1)) with { MinAge = 3, MaxAge = 10, Provider = "Ottawa Public Library" };
        var second = story with { Start = Now.AddDays(8), End = Now.AddDays(8).AddHours(2) };
        var third = story with { Start = Now.AddDays(15), End = Now.AddDays(15).AddHours(2) };
        var puppets = Event("Puppet show", Now.AddDays(3), "Theatre", 6) with { ImagePath = "/images/puppets.jpg" };
        var remote = Event("Puppets in Ottawa", Now.AddDays(3)) with { Latitude = 45.42, Longitude = -75.70 };
        var other = Event("Skating", Now.AddDays(2)) with { Category = "Sport" };
        var borrowed = Event("Borrowed picture", Now.AddDays(4)) with { ImagePath = "https://elsewhere.example.org/a.jpg" };
        await Save(third, puppets, remote, story, other, second, borrowed);

        using var json = JsonDocument.Parse(await visitor.GetStringAsync("/api/events/" + Short(story)));
        var page = json.RootElement;
        Assert.Equal((3, 10), (page.GetProperty("ages").GetProperty("min").GetInt32(), page.GetProperty("ages").GetProperty("max").GetInt32()));
        Assert.Equal("Ottawa Public Library", page.GetProperty("provider").GetString());
        Assert.Equal([Short(second), Short(third)], page.GetProperty("otherDates").EnumerateArray().Select(d => d.GetProperty("slug").GetString()![^16..]));
        Assert.Equal(second.Start, page.GetProperty("otherDates")[0].GetProperty("start").GetDateTimeOffset());
        var related = page.GetProperty("related").EnumerateArray().ToArray();
        Assert.Equal(["Puppet show", "Borrowed picture"], related.Select(r => r.GetProperty("title").GetString()));
        Assert.Equal(("puppet-show-theatre-" + Short(puppets), 6m, "/images/puppets.jpg"), (related[0].GetProperty("slug").GetString(),
            related[0].GetProperty("price").GetDecimal(), related[0].GetProperty("photo").GetString()));
        Assert.False(related[1].TryGetProperty("photo", out _));

        using var plain = JsonDocument.Parse(await visitor.GetStringAsync("/api/events/" + Short(other)));
        foreach (var absent in new[] { "ages", "otherDates", "related", "provider" })
            Assert.False(plain.RootElement.TryGetProperty(absent, out _), absent);
    }

    // L2-294 criterion 5.
    [Fact]
    public async Task ALiveScoreIsPartOfTheAnswer()
    {
        var story = Event("Animal tales storytime", Now.AddDays(1));
        await Save(story);
        using (var scope = app.Services.CreateScope())
        {
            var factors = EventScore.Factors.Select(_ => new Infrastructure.Scores.Factor(88, "A reason from the sources.")).ToArray();
            await scope.ServiceProvider.GetRequiredService<Infrastructure.Scores.ScoreStore>().Save(Verification.EventId(story),
                Infrastructure.Scores.ScoreState.First(new(88, [], factors, "model", "prompt", Now)), default);
        }
        using var json = JsonDocument.Parse(await visitor.GetStringAsync("/api/events/" + Short(story)));
        Assert.Equal(88, json.RootElement.GetProperty("score").GetProperty("number").GetInt32());
        Assert.Equal(0, json.RootElement.GetProperty("score").GetProperty("sources").GetInt32());
    }

    // L2-298 criterion 1.
    [Fact]
    public async Task AnEventWhoseRegistrationHasClosedReadsAsSoldOut()
    {
        var closed = Event("Day camp", Now.AddDays(3)) with { RegisterBy = Now.AddHours(-1) };
        await Save(closed);
        Assert.Equal("sold-out", (await Read(closed)).Status);
    }

    // L2-304 criterion 5.
    [Fact]
    public async Task TheCleanUpErasesDetailsOnlyForEventsWhosePageHasExpired()
    {
        var (open, leaving) = (Event("Open", Now.AddDays(60)), Event("Leaving", Now.AddDays(3)));
        await Save(open, leaving);
        await using (var db = Database())
        {
            foreach (var id in new[] { Verification.EventId(open), Verification.EventId(leaving), new string('a', 64) })
                db.EventDetails.Add(new() { EventId = id, Key = "summary", Value = "\"Hello\"", ChangedBy = "Ada" });
            await db.SaveChangesAsync();
        }
        // The source drops one event, which is kept for 30 days and so keeps its details.
        clock.Advance(TimeSpan.FromHours(1));
        await Save(open);
        async Task<string[]> Held()
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<EventDetailStore>()
                .Erase(scope.ServiceProvider.GetRequiredService<Application.IListings>(), default);
            await using var db = Database();
            return [.. (await db.EventDetails.Select(row => row.EventId).ToListAsync()).Order()];
        }
        Assert.Equal(new[] { Verification.EventId(open), Verification.EventId(leaving) }.Order(), await Held());

        clock.Advance(TimeSpan.FromDays(34));
        await Save(Event("Later", clock.GetUtcNow().AddDays(1)), open);
        Assert.Equal([Verification.EventId(open)], await Held());
    }
}
