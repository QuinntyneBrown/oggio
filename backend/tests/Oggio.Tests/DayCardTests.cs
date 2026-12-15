// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the day card reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class DayCardTests
{
    private static readonly Source Calendar = CalendarIndexTests.Calendar with
    {
        Format = "local-program", DayCards = new([new("https://calendar.example/admission")])
    };

    private const string Card = """
        <article class="node--type-event node--view-mode-card">
          <a href="/events/winter/">
            <div class="event-dates">
              <span class="event-start-date"><span class="month">JAN</span><span class="day">2</span></span>
            </div>
            <h3><span class="field--name-title"><p>Family walk at...</p></span></h3>
            <div class="field--name-field-interests"><div class="field__item">Free</div></div>
          </a>
        </article>
        """;

    private const string Detail = """
        <link rel="canonical" href="https://calendar.example/events/winter/">
        <h1><span class="field--name-title">Family walk at dawn: Wildflowers</span></h1>
        <article class="node--type-event node--view-mode-full">
          <div class="field--name-field-event-date field--type-smartdate">
            <div class="start-date-wrapper"><div class="field__item">January 2, 2032 - 7:15am</div></div>
            <div class="end-date-wrapper"><div class="field__item">January 2, 2032 - 8:15am</div></div>
          </div>
          <div class="field--name-field-wayfinding-term"><div class="field--name-name">Hall</div></div>
          <div class="field--name-body">Join a community science project. Children under the age of 14
            must be accompanied by an adult.</div><a href="/admission">FAQ</a>
        </article>
        <article class="node--view-mode-teaser">Sold out. Adults only.</article></html>
        """;

    private const string Rules = """
        <link rel="canonical" href="https://calendar.example/admission">
        <article class="node--type-page node--view-mode-full">
        <h2>Family walk at dawn</h2>
        <p>All ages welcome. Please register.</p></article></html>
        """;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChecksRulesOnceAndFiltersOldAndDistantDatesBeforeFetching(bool available)
    {
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2031, 12, 28, 16, 0, 0, TimeSpan.Zero));
        var catalog = Infrastructure.LocalData.Load();
        var reader = new LocalProgramAdapter(catalog);
        var handler = new RefreshHandler(store, pages, [reader], catalog, clock, new CalendarIndex());
        pages.Bodies["/whats-on/"] = Card + Card.Replace("winter", "other").Replace("Free", "Outdoors") +
            Card.Replace("winter", "old").Replace("JAN", "DEC") +
            Card.Replace("winter", "future").Replace("JAN", "JUN") + "</html>";
        pages.Bodies["/events/winter/"] = Detail;
        pages.Bodies["/events/other/"] = Detail.Replace("winter", "other").Replace("Wildflowers", "Trees");
        if (available) pages.Bodies["/admission"] = Rules;
        if (available)
        {
            await handler.Handle(new(Calendar), default);
            var items = store.Latest!.Listings;
            Assert.Equal(2, items.Length);
            var first = Assert.Single(items, x => x.Price == 0m);
            Assert.Null(Assert.Single(items, x => x.Title.EndsWith("Trees", StringComparison.Ordinal)).Price);
            Assert.Equal(12, first.Start.UtcDateTime.Hour);
            Assert.Contains("Science", first.Interests);
            Assert.Contains("supervision", first.Audience);
            var changed = new CalendarIndex().Details(Calendar, Card.Replace("Free", "Outdoors") + "</html>")[0];
            Assert.False((changed with { Day = new(2032, 1, 2) }).Matches(first));
        }
        else
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => handler.Handle(new(Calendar), default));
            Assert.Null(store.Latest);
        }
        Assert.Single(pages.Visits, x => x.AbsolutePath == "/admission");
        Assert.Equal(4, pages.Visits.Count);
    }

    [Fact]
    public async Task RechecksIndependentAdmissionPolicyEvenWhenDetailsAdvertiseValidators()
    {
        var pages = new CalendarIndexTests.Pages { Tag = "\"unchanged\"" };
        pages.Bodies["/whats-on/"] = Card + "</html>";
        pages.Bodies["/events/winter/"] = Detail;
        pages.Bodies["/admission"] = Rules;
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2032, 1, 1, 16, 0, 0, TimeSpan.Zero));
        var catalog = Infrastructure.LocalData.Load();
        var handler = new RefreshHandler(store, pages, [new LocalProgramAdapter(catalog)], catalog,
            clock, new CalendarIndex());
        await handler.Handle(new(Calendar), default);
        Assert.Single(store.Latest!.Listings);
        clock.Advance(TimeSpan.FromHours(2));
        pages.Bodies["/admission"] = Rules.Replace("All ages welcome", "Adults only");
        await handler.Handle(new(Calendar), default);
        Assert.Empty(store.Latest!.Listings);
        Assert.Equal(2, pages.Visits.Count(x => x.AbsolutePath == "/admission"));
    }

    [Fact]
    public async Task DiscardsConflictingRulesAndUnknownLinksWithoutFollowingThem()
    {
        var reader = new LocalProgramAdapter();
        var link = new CalendarIndex().Details(Calendar, Card + "</html>")[0];
        var detail = Calendar with { Url = link.Url };
        Task<Listing[]> Read(string content, string rules = Rules) =>
            reader.ReadCard(detail, link.DateHint!, content, uri => Task.FromResult(rules));
        Assert.Null(Assert.Single(await Read(Detail.Replace("Join", "Fee $12. Join"))).Price);
        foreach (var text in new[] { "Ages 8+", "No minors", "Adult only", "Zoom meeting", "Postponed", "Sold out" })
            Assert.Empty(await Read(Detail.Replace("Join", text + ". Join")));
        foreach (var text in new[] { "Not all ages", "Ages 10 and older", "Adult only", "Registration is closed" })
            Assert.Empty(await Read(Detail, Rules.Replace("All ages", text)));
        Assert.Empty(await Read(Detail.Replace("Hall", "Other place")));
        Assert.Empty(await Read(Detail.Replace("7:15am", "9:15am")));
        Assert.Empty(await Read(Detail, Rules.Replace("at dawn", "in daylight")));
        Assert.Empty(await reader.ReadCard(detail, link.DateHint!, Detail.Replace("/admission", "/other"),
            _ => throw new InvalidOperationException()));
        await Assert.ThrowsAsync<InvalidDataException>(() => Read(Detail.Replace("winter/", "other/")));
        await Assert.ThrowsAsync<InvalidDataException>(() => Read(Detail, Rules.Replace("admission", "other")));
    }

    [Fact]
    public void LooksAcrossNewYearWithoutConfusingLastYearsSessions()
    {
        var index = new CalendarIndex();
        var link = Assert.Single(index.Details(Calendar, Card + "</html>"));
        var first = new DateOnly(2031, 12, 14);
        var day = link.DateHint!.Upcoming(first);
        Assert.Equal(new DateOnly(2032, 1, 2), day);
        Assert.Null(link.DateHint.Upcoming(first.AddDays(-11)));
        Assert.Null(link.DateHint.Upcoming(day!.Value.AddDays(1)));
        link = link with { Day = day };
        var at = new DateTimeOffset(2032, 1, 3, 1, 30, 0, TimeSpan.Zero);
        var item = new Listing("Family walk at dusk", at, at.AddHours(1), "Hall", 43.6, -79.6,
            link.Url.AbsoluteUri, null, 0, 99, [], null);
        Assert.True(link.Matches(item));
        Assert.False(link.Matches(item with { Start = at.AddYears(-1) }));
        Assert.False(link.Matches(item with { Start = at.AddHours(5) }));
        Assert.False(link.Matches(item with { Title = "Other activity" }));
        var leap = link.DateHint with { Month = 2, Day = 29 };
        Assert.NotNull(leap.Upcoming(new(2032, 2, 12)));
        Assert.Null(leap.Upcoming(new(2033, 2, 12)));
        foreach (var (from, to) in new[] { ("JAN", "WIN"), ("JAN", "123"), (">2<", ">33<"),
            ("Family walk at", "Sold out family walk"), ("Family walk at", "Fam"),
            ("</div>", "<span class='event-end-date'>More</span></div>"), ("/winter/", "/a/b/") })
            Assert.Empty(index.Details(Calendar, Card.Replace(from, to) + "</html>"));
    }

    [Fact]
    public void OnlyReviewedPagesOnTheSameSiteCanSupplyRules()
    {
        static Registry Read(Source source)
        {
            using var data = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(data);
        }
        Assert.Single(Read(Calendar).Sources);
        Assert.Throws<InvalidDataException>(() => Read(Calendar with { ConfirmStarts = true }));
        foreach (var uri in new[] { "http://calendar.example/admission", "https://different.example/admission",
            "https://calendar.example/events/session", "https://calendar.example/admission?id=1", "https://calendar.example/" })
            Assert.Throws<InvalidDataException>(() => Read(Calendar with { DayCards = new([new(uri)]) }));
    }
}
