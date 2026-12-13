using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Tests;

public class ParserTests
{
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
