// Acceptance Test
// Traces to: L2-058, L2-115, L2-390
// Description: An event stays listed until it ends however long ago its source, its page, its schedule or the film feed was checked, and Admin Events says when that was.
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Api;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Tests;

public class KeepListedTests
{
    // The clock of AdminApiTests.Site: Friday 18 December 2026, 4:30 pm in Toronto.
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 21, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LastRead = Now.AddDays(-3);
    private const string Venue = "https://venue.example.org/whats-on/";
    private const string Tickets = "https://tickets.example.org/feed";

    // Saturday 6:45 pm in Toronto, as its venue listed it three days ago.
    private static readonly Listing Saturday = new("Illuminair: Frost & Fire", new(2026, 12, 19, 23, 45, 0, TimeSpan.Zero),
        new(2026, 12, 20, 0, 15, 0, TimeSpan.Zero), "Community Square", 43.63859, -79.38332,
        "https://venue.example.org/event/illuminair/", 0, 0, 120, [], LastRead);

    private static FeedSnapshot Read(string source, DateTimeOffset at, params Listing[] listings) =>
        new(source, at, null, null, listings);

    private sealed class Snapshots(params FeedSnapshot[] feeds) : IListings
    {
        public Task<Listing[]> Read(CancellationToken token) => Task.FromResult(Verification.Merge(feeds, Now));
        public async Task<EventInventory> ReadInventory(CancellationToken token) =>
            new(await Read(token), []) { Upcoming = new(() => Verification.Upcoming(feeds, Now)) };
    }

    [Theory]
    [InlineData(47)]
    [InlineData(48)]
    [InlineData(72)]
    [InlineData(24 * 30)]
    public void ASourceReadAnyTimeAgoStillListsItsUpcomingEvents(int hours)
    {
        var item = Saturday with { VerifiedAt = Now.AddHours(-hours) };
        var listed = Assert.Single(Verification.Merge([Read(Venue, Now.AddHours(-hours), item)], Now));
        Assert.Equal(item.Title, listed.Title);
        Assert.Equal(item.VerifiedAt, listed.VerifiedAt);
    }

    [Fact]
    public void APublisherFileGeneratedLongAgoStillListsItsEvents()
    {
        var feed = Read(Venue, Now.AddHours(-1), Saturday) with { GeneratedAt = Now.AddDays(-5) };
        Assert.Single(Verification.Merge([feed], Now));
    }

    [Fact]
    public void TheSaturdayShowingsSurviveBesideAFreshCopyOfFridayOnly()
    {
        var friday = Saturday with
        {
            Start = Now.AddHours(3), End = Now.AddHours(4), Venue = "Harbourfront Centre", MinAge = 18, VerifiedAt = Now.AddHours(-4)
        };
        var merged = Verification.Merge([Read(Venue, LastRead, Saturday), Read(Tickets, Now.AddHours(-4), friday)], Now);
        Assert.Equal(["Harbourfront Centre", "Community Square"], merged.OrderBy(e => e.Start).Select(e => e.Venue));
    }

    [Fact]
    public void APageCheckOfAnyAgeIsEvidenceAndAMissingOneIsNot()
    {
        var page = new Uri(Saturday.Url);
        var checks = new DetailChecks([], 0, 0);
        var feed = Read(Venue, LastRead, Saturday) with { Details = checks };
        Assert.Empty(Verification.Merge([feed], Now));
        checks.Attempts[checks.Key(page)] = LastRead;
        Assert.Single(Verification.Merge([feed], Now));
        Assert.Single(Verification.Merge([Read(Venue, LastRead, Saturday with { DetailCheckedAt = LastRead })], Now));
        // The job still fetches the page again once its last check is 48 hours old.
        Assert.False(checks.Fresh(page, Now));
    }

    [Fact]
    public void WhatWasLeftOutForOtherReasonsStaysOut()
    {
        var ended = Saturday with { Title = "Ended", Start = Now.AddHours(-3), End = Now.AddHours(-2) };
        var uncertain = Saturday with { Title = "Uncertain hours", HoursUncertain = true };
        var limited = Saturday with { Title = "Audience limit passed", AudienceUntil = Now.AddMinutes(-1) };
        var closed = Saturday with { Title = "Registration closed", RegisterBy = Now.AddMinutes(-1) };
        var merged = Verification.Merge([Read(Venue, LastRead, Saturday, ended, uncertain, limited, closed)], Now);
        Assert.Equal(["Ended", "Illuminair: Frost & Fire"], merged.Select(e => e.Title).Order());
        // An ended event is dropped by each reader, as before.
        Assert.Equal("Illuminair: Frost & Fire", Assert.Single(Verification.Upcoming([Read(Venue, LastRead, Saturday, ended)], Now)).Item.Title);
    }

    [Fact]
    public void AFilmFeedReadLongAgoStillShowsItsFilms()
    {
        var family = new Household(new() { ["child1-age"] = ["9"] });
        var day = new DateOnly(2026, 12, 18);
        var film = new Film(42, "Lighthouse Fox", "PG", 108, day.AddMonths(2), "/api/films/42/poster", "Adventure", "A rescue.");
        var catalogue = new FilmCatalogue(Now.AddDays(-9), new(), [film]);
        Assert.Equal(film, Assert.Single(catalogue.Ahead(family, day, Now)));
    }

    [Fact]
    public async Task AdminEventsListsAnEventFromASourceReadThreeDaysAgoAndSaysWhen()
    {
        var friday = Saturday with { Start = Now.AddHours(3), End = Now.AddHours(4), Venue = "Harbourfront Centre", VerifiedAt = Now.AddHours(-4) };
        var listings = new Snapshots(Read(Venue, LastRead, Saturday), Read(Tickets, Now.AddHours(-4), friday));
        await using var site = new AdminApiTests.Site(extend: builder =>
            builder.ConfigureServices(services => services.AddSingleton<IListings>(listings)));
        using var browser = site.Browser();
        await site.SignIn(browser, AdminApiTests.Owner);
        var list = await browser.GetFromJsonAsync<JsonElement>("/api/admin/events");
        var rows = list.GetProperty("events").EnumerateArray().Where(e => e.GetProperty("title").GetString() == Saturday.Title)
            .ToDictionary(e => e.GetProperty("venue").GetString()!, e => e.GetProperty("id").GetString()!);
        Assert.Equal(["Community Square", "Harbourfront Centre"], rows.Keys.Order());
        var facts = list.GetProperty("facts");
        // The Toronto day, as the row says it: "Checked Dec 15".
        Assert.Equal("2026-12-15", facts.GetProperty(rows["Community Square"]).GetProperty("lastChecked").GetString());
        Assert.Equal("2026-12-18", facts.GetProperty(rows["Harbourfront Centre"]).GetProperty("lastChecked").GetString());
        // The original concert comes from no source, so nothing was checked.
        Assert.Equal(JsonValueKind.Null, facts.GetProperty(AdminEvent.Original.Id).GetProperty("lastChecked").ValueKind);
    }
}
