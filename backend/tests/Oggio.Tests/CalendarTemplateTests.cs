// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the calendar template reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class CalendarTemplateTests
{
    private static readonly Source Calendar = CalendarIndexTests.Calendar with
    {
        Format = "local-program", DetailPath = null,
        Venues = new() { ["20 Square, Town"] = new(43.6, -79.61, "Hall") }
    };

    internal const string Example = """
        <link rel=canonical href="https://calendar.example/whats-on/">
        <main>
          <h1>Summer Stalls</h1>
          <p>All ages welcome</p>
          <aside aria-label="Event details">
            <p>Sunday &amp; Monday, June 12–13, 2033</p><p>Hall</p>
            <dl>
              <dt>Market</dt><dd>9:00 am – 1:30 pm, both days</dd>
              <dt>Workshop</dt><dd>10:30 – 11:30 am, both days</dd>
              <dt>Entry</dt><dd>Free admission</dd>
              <dt>Where</dt><dd>20 Square, Town</dd>
            </dl>
            <a href="https://calendar.google.com/calendar/render?action=TEMPLATE&amp;text=Summer+Stalls&amp;dates=20330612T130000Z%2F20330612T173000Z&amp;location=20+Square%2C+Town&amp;recur=RRULE%3AFREQ%3DDAILY%3BCOUNT%3D2">Add</a>
          </aside>
        </main>
        """;

    private static Listing[] Read(string html) => new LocalProgramAdapter().Parse(Calendar, html + "</html>").ToArray();

    [Fact]
    public void ExpandsOnlyExplicitLocalDatesUsingTheOrganiserPageAsTheLink()
    {
        var rows = Read(Example);
        Assert.Equal([12, 13], rows.Select(r => r.Start.Day));
        Assert.All(rows, r =>
        {
            Assert.Equal("Summer Stalls", r.Title);
            Assert.Equal("Hall", r.Venue);
            Assert.Equal(Calendar.Url.AbsoluteUri, r.Url);
            Assert.Equal(TimeSpan.FromHours(4.5), r.End - r.Start);
            Assert.Equal(9, r.Start.Hour);
            Assert.Equal(0m, r.Price);
        });
        var next = Example.Replace("2033", "2034").Replace("Sunday &amp; Monday", "Monday &amp; Tuesday")
            .Replace("Summer", "Community").Replace("Free admission", "Check fees");
        Assert.Equal(2, Read(next).Length);
        Assert.All(Read(next), r => Assert.Null(r.Price));
        Assert.All(Read(Example.Replace("</dl>", "<dt>Cost</dt><dd>$8 with wristband</dd></dl>")),
            r => Assert.Null(r.Price));
        var one = next.Replace(" &amp; Tuesday", "").Replace("–13", "").Replace(", both days", "")
            .Replace("&amp;recur=RRULE%3AFREQ%3DDAILY%3BCOUNT%3D2", "");
        Assert.Single(Read(one));
    }

    [Theory]
    [InlineData("June 12", "June 11")]
    [InlineData("–13", "–14")]
    [InlineData("Sunday", "Monday")]
    [InlineData("1:30 pm", "1:00 pm")]
    [InlineData("9:00 am", "9:00 pm")]
    [InlineData("All ages", "Members only")]
    [InlineData("All ages", "All ages, minimum age 8")]
    [InlineData("All ages", "Sold out. All ages")]
    [InlineData("20330612T173000", "20330613T173000")]
    [InlineData("20+Square", "Another+Square")]
    [InlineData("20 Square", "New Square")]
    [InlineData("Summer+Stalls", "Old+Stalls")]
    [InlineData("calendar.google.com", "calendar.google.com.invalid")]
    [InlineData("TEMPLATE", "TEMPLATE&amp;text=Summer+Stalls")]
    [InlineData("TEMPLATE", "TEMPLATE&amp;exclude=20330613")]
    [InlineData("DAILY", "WEEKLY")]
    [InlineData("COUNT%3D2", "COUNT%3D999999")]
    [InlineData("COUNT%3D2", "COUNT%3D2%3BBYDAY%3DSU")]
    [InlineData("both days", "Sunday only")]
    public void RejectsUnsupportedOrConflictingInformation(string from, string to) => Assert.Empty(Read(Example.Replace(from, to)));

    [Fact]
    public void DeclinesUtcRepeatsThatShiftAwayFromPublishedHoursAtDaylightSaving()
    {
        var transition = Example.Replace("Sunday &amp; Monday, June", "Saturday &amp; Sunday, March")
            .Replace("20330612T13", "20330312T14").Replace("20330612T17", "20330312T18");
        Assert.Empty(Read(transition));
    }
}
