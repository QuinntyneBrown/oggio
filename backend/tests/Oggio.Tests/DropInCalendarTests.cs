using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class DropInCalendarTests
{
    private static readonly Source Board = new("Sample", "local-drop-in", new Uri("https://calendar.example.org/local/"),
        "America/Toronto", true, "https://calendar.example.org/terms", new() { ["Town Hall"] = new(43.6, -79.5) });

    private static string Page(string label, string details) => $$"""
        <html><h1>Town Hall</h1><p class="trust"><b>Last checked: 2029-01-18</b></p>
        <section class="day" id="d-2029-01-23"><ul><li class="session">
          <p class="s-time"><b><bdi>11:40 am</bdi></b><span>to <bdi>12:15 pm</bdi></span></p>
          <p class="s-title">Future Shapes <span class="tag">{{label}}</span></p>
          <p class="s-meta">{{details}}</p><a href="https://provider.example.org/" class="s-go">Visit</a>
        </li></ul></section></html>
        """;

    [Theory]
    [InlineData("Ages 0 to 6", 0, 6)]
    [InlineData("Birth to 12 months", 0, 0)]
    [InlineData("Birth to 18 months", 0, 0)]
    [InlineData("36 to 48 months", 3, 3)]
    [InlineData("12 months to 6 years", 1, 6)]
    [InlineData("Ages 10 to 17", 10, 17)]
    public void UsesThePublisherDayVisibleTimesAndExplicitAgeRange(string ages, int low, int high)
    {
        var (items, stamp) = new DropInCalendar().Read(Board, Page("Family", ages + " <i>·</i> Free"));
        var one = Assert.Single(items);
        Assert.Equal(new DateTimeOffset(2029, 1, 18, 5, 0, 0, TimeSpan.Zero), stamp);
        Assert.Equal(new DateTimeOffset(2029, 1, 23, 16, 40, 0, TimeSpan.Zero), one.Start);
        Assert.Equal(TimeSpan.FromMinutes(35), one.End - one.Start);
        Assert.Equal("Future Shapes", one.Title);
        Assert.Equal(low, one.MinAge);
        Assert.Equal(high, one.MaxAge);
        Assert.Equal(0, one.Price);
        Assert.True(one.ChildRequired);
    }

    [Fact]
    public void RequiresTrustedVenueSourceAndAudience()
    {
        var reader = new DropInCalendar();
        var html = Page("All ages", "");
        var item = Assert.Single(reader.Parse(Board, html));
        Assert.Null(item.Price);
        Assert.Empty(reader.Parse(Board, Page("Family", "Free")));
        Assert.Empty(reader.Parse(Board, Page("Kids", "Ages 10 to 6")));
        Assert.Empty(reader.Parse(Board, Page("Kids", "Ages 5 years")));
        Assert.Empty(reader.Parse(Board, Page("Family", "15 to 24 months")));
        Assert.Empty(reader.Parse(Board, html.Replace("Town Hall", "Unknown")));
        Assert.Empty(reader.Parse(Board, html.Replace("Future Shapes", "Sold out")));
        Assert.Throws<InvalidDataException>(() => reader.Read(Board, html.Replace("Last checked", "Unknown")));
        Assert.Throws<InvalidDataException>(() => reader.Read(Board, html.Replace("</html>", "")));
    }
}
