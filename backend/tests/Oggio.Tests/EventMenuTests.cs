// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the event menu reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class EventMenuTests
{
    private static readonly Source Calendar = CalendarIndexTests.Calendar with
    {
        Format = "local-program", DetailPath = "/", EventMenu = new("https://calendar.example/groups/")
    };

    private const string Navigation = """
        <nav>
          <a href="/outside/">Not a programme</a>
          <ul><li><a href="/staff/">People</a><ul><li><a href="/people/">Outside scope</a></li></ul></li>
          <li><a href="/groups/">Events</a><ul>
            <li><a href="/stroll/">Spring Walk</a></li>
            <li><a href="/stroll/">Spring Walk</a></li>
            <li><a href="/other/" rel=nofollow>Unapproved</a></li>
            <li><a href="/jump/over/">Nested</a></li>
            <li><a href="https://elsewhere.example/event/">Register</a></li>
          </ul></li></ul>
        </nav></html>
        """;

    internal const string Announcement = """
        <link rel="canonical" href="https://calendar.example/stroll/">
        <h1>2033 Spring Walk</h1>
        <div class="kc_text_block"><h2><b>Sunday, June 12, 2033<br>9:30 – 11:15 am<br>Donations requested</b></h2></div>
        <div class="kc_text_block"><p>All ages welcome. Children must be supervised. We meet at Hall.</p>
        <p>This is a guided nature hike. If the event is cancelled due to rain, we will contact you.</p></div>
        """;

    [Theory]
    [InlineData("https://other.example/groups/")]
    [InlineData("https://calendar.example/")]
    [InlineData("https://calendar.example/groups/?all=1")]
    [InlineData("http://calendar.example/groups/")]
    public void RootPathsRequireAnApprovedMenu(string target)
    {
        using var data = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([Calendar with
        {
            EventMenu = new(target)
        }])));
        Assert.Throws<InvalidDataException>(() => Registry.Read(data));
    }

    [Fact]
    public async Task FollowsDirectChildrenOfTheEventMenuOnlyAndMatchesTheFullHeading()
    {
        var pages = new CalendarIndexTests.Pages();
        var store = new FakeFeed();
        var clock = new Clock(new DateTimeOffset(2033, 6, 10, 16, 0, 0, TimeSpan.Zero));
        var catalog = Infrastructure.LocalData.Load();
        var handler = new RefreshHandler(store, pages, [new LocalProgramAdapter(catalog)],
            catalog, clock, new CalendarIndex());
        pages.Bodies["/whats-on/"] = Navigation;
        pages.Bodies["/stroll/"] = Announcement + "</html>";
        await handler.Handle(new(Calendar), default);
        var session = Assert.Single(store.Latest!.Listings);
        Assert.Equal(2, pages.Visits.Count);
        Assert.Equal("2033 Spring Walk", session.Title);
        Assert.Equal(TimeSpan.FromMinutes(105), session.End - session.Start);
        Assert.Null(session.Price);
        Assert.Contains("donation", session.Audience);
        Assert.Contains("Nature walks", session.Interests);
        clock.Advance(TimeSpan.FromHours(2));
        pages.Bodies["/whats-on/"] = Navigation.Replace("Spring Walk", "Another outing");
        await handler.Handle(new(Calendar), default);
        Assert.Empty(store.Latest!.Listings);
    }

    [Theory]
    [InlineData("Sunday", "Saturday")]
    [InlineData("All ages", "Experts")]
    [InlineData("Children", "Sold out. Children")]
    [InlineData("If the event", "This event")]
    [InlineData("Hall.", "Hallway.")]
    [InlineData("Hall.", "Hall. Meet at Hall again.")]
    [InlineData("11:15 am", "9:00 am")]
    [InlineData("11:15 am", "11:15 am or 1:30 - 3:00 pm")]
    [InlineData("Sunday", "Sunday, June 5, 2033 and Sunday")]
    [InlineData("/stroll/", "/other/")]
    public void RequiresOneCoherentSession(string from, string to)
    {
        var reader = new LocalProgramAdapter();
        var detail = Calendar with { Url = new(Calendar.Url, "/stroll/") };
        Assert.Empty(reader.Parse(detail, Announcement.Replace(from, to) + "</html>"));
    }
}
