// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify calendar and structured-data parsers skip cancelled, unusable and unclear events and never invent a date.
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Tests;

public class ParserTests
{
    private static Source Calendar(string format) => new("Toronto", format, new("https://example.org/events"),
        "America/Toronto", true, "https://example.org/terms", new() { ["Pool"] = new(43.65, -79.38) });

    [Theory]
    [InlineData("12:15")]
    [InlineData("January 2 12:15pm")]
    [InlineData("2026-02-29T19:30:00")]
    [InlineData("2026-12-20T18:20:00EST")]
    [InlineData("2026-08-16T10:30:00+19:00")]
    public void NeverInventsADateOrYear(string value) => Assert.Null(Facts.ParseDate(value, "America/Toronto"));

    [Theory]
    [InlineData("CLASS:PRIVATE")]
    [InlineData("CLASS:CONFIDENTIAL")]
    [InlineData("STATUS:TENTATIVE")]
    [InlineData("STATUS:CANCELLED")]
    [InlineData("RRULE:FREQ=WEEKLY")]
    [InlineData("EXDATE:20260711T140000Z")]
    [InlineData("RECURRENCE-ID:20260711T140000Z")]
    public void SkipsInvitationsExceptionsAndCancelledUpdates(string property)
    {
        var item = """
            BEGIN:VEVENT
            UID:test
            SUMMARY:Music
            DTSTART:20260711T140000Z
            DTEND:20260711T150000Z
            LOCATION:Pool
            URL:https://example.org/show
            END:VEVENT
            """;
        string File(string body) => "BEGIN:VCALENDAR\nVERSION:2.0\n" + body + "\nEND:VCALENDAR";
        var adapter = new CalendarAdapter();
        var source = Calendar("ical");
        var modified = item.Replace("UID:test", "UID:test\n" + property);
        Assert.Single(adapter.Parse(source, File(item)));
        Assert.Empty(adapter.Parse(source, File(modified)));
        Assert.Empty(adapter.Parse(source, File("METHOD:REQUEST\n" + item)));
        if (property == "STATUS:CANCELLED")
            Assert.Empty(adapter.Parse(source, File(item + "\n" + modified)));
    }

    private static Oggio.Domain.Listing[] Structured(string fields)
    {
        var html = $$$"""
            <script type="application/ld+json">
            {"@type":"MusicEvent","name":"Jazz","startDate":"2026-07-11T19:00","endDate":"2026-07-11T21:00",
             "location":{"@type":"Place","name":"Pool"},{{{fields}}}}
            </script>
            """;
        return new SchemaAdapter().Parse(Calendar("jsonld"), html).ToArray();
    }

    [Theory]
    [InlineData("\"url\":\"https://127.0.0.1/a\"")]
    [InlineData("\"url\":\"https://host.local./a\"")]
    [InlineData("\"url\":\"https://host.example:8443/a\"")]
    [InlineData("\"url\":\"http://host.example/a\"")]
    [InlineData("\"eventStatus\":\"NotEventScheduled\"")]
    [InlineData("\"eventAttendanceMode\":\"https://schema.org/OnlineEventAttendanceMode\"")]
    [InlineData("\"offers\":[{\"availability\":\"https://schema.org/SoldOut\"}]")]
    [InlineData("\"typicalAgeRange\":\"9-unlisted\"")]
    public void SkipsUnusableLinksTimesAndAttendance(string fields) => Assert.Empty(Structured(fields));

    [Fact]
    public void UsesOnlyUnambiguousAdmissionAndResolvesRelativeLinks()
    {
        Assert.Null(Assert.Single(Structured("\"offers\":[{\"price\":0},{\"price\":5}]")).Price);
        Assert.Null(Assert.Single(Structured("\"offers\":{\"price\":10,\"priceCurrency\":\"USD\"}")).Price);
        Assert.Null(Assert.Single(Structured("\"isAccessibleForFree\":false,\"offers\":{\"price\":0}")).Price);
        var paid = Assert.Single(Structured("\"url\":\"/jazz\",\"offers\":{\"price\":9.5,\"priceCurrency\":\"CAD\"}"));
        Assert.Equal("https://example.org/jazz", paid.Url);
        Assert.Equal(9.5m, paid.Price);
    }

    [Theory]
    [InlineData("program.ics", "ical")]
    [InlineData("items.xml", "rss")]
    [InlineData("atom.xml", "rss")]
    [InlineData("ottawa.xml", "rss")]
    [InlineData("event.html", "jsonld")]
    public void ExtractsTimedFactsOnly(string file, string format)
    {
        var source = new Source("Ottawa", format, new Uri("https://example.org"), "America/Toronto", true, "open", new() { ["Pool"] = new(43.65, -79.38) });
        using var stream = typeof(ParserTests).Assembly.GetManifestResourceStream("Oggio.Tests.Fixtures." + file)!;
        using var reader = new StreamReader(stream);
        IEventAdapter parser = format switch { "ical" => new CalendarAdapter(), "rss" => new FeedAdapter(), _ => new SchemaAdapter() };
        var item = Assert.Single(parser.Parse(source, reader.ReadToEnd()));
        Assert.Equal("https://example.org/play", item.Url);
        Assert.Equal(DateTimeOffset.Parse("2026-07-11T14:00:00Z"), item.Start);
        Assert.Equal("Pool", item.Venue);
        Assert.Equal(43.65, item.Latitude, 3);
        Assert.Null(item.VerifiedAt);
        if (format == "jsonld") { Assert.Equal(3, item.MinAge); Assert.Equal(10, item.MaxAge); Assert.Equal(0, item.Price); }
    }
}
