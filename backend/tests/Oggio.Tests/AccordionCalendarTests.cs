// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the accordion calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class AccordionCalendarTests
{
    private static readonly Source Source = CalendarIndexTests.Calendar with
    {
        Format = "local-accordion", DetailPath = null, Credit = "Town",
        Venues = new() { ["Hill"] = new(43, -79, "Hill Park") }
    };
    private static readonly Catalog Data = LocalData.Load();
    private static string Panel(int id, string day = "Tuesday, February 29, 2028", string time = "1:00 PM") => $"""
        <div class="accordion-item">
          <h2 id=heading{id}><button aria-controls=collapse{id} data-bs-target="#collapse{id}">
            {day} - {time} - <strong>Hill</strong> - <strong>Event Title&nbsp;: </strong> Snow Day</button></h2>
          <div id=collapse{id} aria-labelledby=heading{id}>
            <div class="accordion-body">
              <div><p class=mb-0>Date: {day.Split(", ", 2)[1]} Time: {time} - 4:00 PM</p></div>
              <div class=mt-2>Crafts for the whole family. No additional fee with a vehicle permit.</div>
              <p class=mt-2><a href="https://other.example/info">More information</a></p>
            </div>
          </div>
        </div>
        """;
    private static string Page(string text) => $"<html><main><div id=accordionEvents>{text}</div></main></html>";
    private static Listing[] Read(string content) => new AccordionCalendar(Data).Parse(Source, content).ToArray();

    [Fact]
    public void RegisterLocalPagesOnlyWithCreditAndAMappedVenue()
    {
        static Registry Load(Source src) => Registry.Read(new MemoryStream(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Registry([src]))));
        Assert.Single(Load(Source).Sources);
        Assert.Throws<InvalidDataException>(() => Load(Source with { Credit = " " }));
        Assert.Throws<InvalidDataException>(() => Load(Source with { Credit = null }));
        Assert.Throws<InvalidDataException>(() => Load(Source with { Credit = "A\nB" }));
        Assert.Throws<InvalidDataException>(() => Load(Source with { Venues = [] }));
        Assert.Throws<InvalidDataException>(() => Load(Source with { Url = new("https://park.example/site?event=1") }));
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == Source.Format);
    }

    [Fact]
    public void APriceInTheDescriptionDoesNotEstablishAdmission()
    {
        var item = Assert.Single(Read(Page(Panel(5).Replace("Crafts", "Parking costs $10.00. Crafts"))));
        Assert.Null(item.Price);
    }

    [Fact]
    public void EachAdvertisedDateMustAgreeAndGetItsOwnLocalOffset()
    {
        var events = Read(Page("<h2>Programme</h2>" + Panel(123) + Panel(124, "Friday, July 20, 2029")));
        Assert.Equal(2, events.Length);
        Assert.Equal(new DateTimeOffset(2028, 2, 29, 18, 0, 0, TimeSpan.Zero), events[0].Start);
        Assert.Equal(new DateTimeOffset(2029, 7, 20, 20, 0, 0, TimeSpan.Zero), events[1].End);
        Assert.Equal("https://calendar.example/whats-on/#heading124", events[1].Url);
        Assert.All(events, e =>
        {
            Assert.Equal("Snow Day", e.Title);
            Assert.Equal("Hill Park", e.Venue);
            Assert.Equal("Town", e.Provider);
            Assert.Contains("Crafts", Oggio.Application.Outings.SearchTopics.Include([e], Data).Single().Interests);
            Assert.Null(e.Price);
        });
    }

    [Theory]
    [InlineData("Tuesday", "Monday")]
    [InlineData("Hill", "Valley")]
    [InlineData("Date: February 29", "Date: February 28")]
    [InlineData("Time: 1:00", "Time: 2:00")]
    [InlineData("4:00 PM", "11:45 AM")]
    [InlineData("aria-controls=collapse2", "aria-controls=collapse1")]
    [InlineData("Snow Day", "Webinar")]
    [InlineData("Crafts", "Sold out! Crafts")]
    [InlineData("Crafts", "Ages 8+ only. Crafts")]
    [InlineData("Crafts", "Teens only. Crafts")]
    [InlineData("Crafts", "The program will begin at 1:30pm. Crafts")]
    [InlineData("Crafts", "Doors open at 12 p.m. Crafts")]
    [InlineData("Snow Day", "Adults only")]
    [InlineData("Snow Day", "Party at 14:15")]
    [InlineData("for the whole family", "about family history")]
    [InlineData("class=mt-2", "class=mt-2 hidden")]
    public void DoesNotInheritFactsFromAnAdjacentPanel(string from, string to)
    {
        Assert.EndsWith("#heading1", Assert.Single(Read(Page(Panel(1) + Panel(2).Replace(from, to)))).Url);
    }

    [Fact]
    public void SkipsDuplicatePanelsAndNonexistentOrAmbiguousLocalTimes()
    {
        Assert.Empty(Read(Page(Panel(1) + Panel(1))));
        Assert.Empty(Read(Page(Panel(2, "Sunday, March 12, 2028", "2:15 AM") +
            Panel(3, "Sunday, November 5, 2028", "1:15 AM"))));
        Assert.Throws<InvalidDataException>(() => Read(Page(Panel(2))[..^7]));
        Assert.Throws<InvalidDataException>(() => Read(Page("<h2>All events cancelled</h2>" + Panel(2))));
        Assert.Throws<InvalidDataException>(() => Read(Page("<h2>Schedule</h2>")));
        Assert.Throws<InvalidDataException>(() => Read(Page(Panel(2)).Replace("<html>", "<html><meta name=robots content=noindex>")));
    }
}
