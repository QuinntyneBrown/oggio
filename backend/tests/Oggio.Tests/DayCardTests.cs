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
          </a>
        </article>
        """;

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
