// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the kakiout calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class KakioutCalendarTests
{
    private static readonly Source Source = CalendarIndexTests.Calendar with
    {
        Url = new("https://events.example/api/v1/events?city=lake-town"),
        Format = "local-kakiout", DetailPath = null,
        NewVenues = new(43.55, 43.75, -79.8, -79.48)
    };
    private readonly KakioutCalendar reader = new();

    private static JsonObject Entry() => JsonNode.Parse("""
        {
          "slug":"spring-lights-2032","city":"lake-town","timezone":"America/Toronto",
          "url":"https://events.example/lake-town/events/spring-lights-2032",
          "title":{"en":"Spring Lights 2032"},"summary":{"en":"An evening family programme."},
          "status":"published","attendance_mode":"offline","all_day":false,"family_friendly":true,
          "ticket_status":null,"age_restriction":null,"duration_minutes":null,
          "price":{"is_free":true,"currency":"CAD","min":null,"max":null,"label":"Free","tiers":null},
          "venue":{"city":"lake-town","name":{"en":"Hall"},"latitude":null,"longitude":null},
          "starts_at":"2032-03-13T18:00:00-05:00","ends_at":"2032-03-15T21:00:00-04:00",
          "practical_info":{"en":[{"label":"Light displays","value":"New sculptures are lit daily from 6–9pm."}]},
          "references":[{"publisher":"Civic Arts","title":"Spring Lights","url":"https://arts.example/festival"}]
        }
        """)!.AsObject();

    private static string Payload(JsonObject[] entries, int page = 1, int? total = null) =>
        JsonSerializer.Serialize(new
        {
            data = entries,
            meta = new
            {
                path = Source.Url.GetLeftPart(UriPartial.Path), per_page = 100,
                current_page = page, last_page = Math.Max(1, ((total ?? entries.Length) + 99) / 100),
                total = total ?? entries.Length
            }
        });

    private Listing[] Read(Action<JsonObject> change)
    {
        var item = Entry();
        change(item);
        return reader.Parse(Source, Payload([item])).ToArray();
    }

    [Fact]
    public async Task DiscoversConfirmedFamilyHoursAcrossClockChangesFromOnePublicRequest()
    {
        var pages = new CalendarIndexTests.Pages();
        var now = new DateTimeOffset(2032, 3, 10, 14, 0, 0, TimeSpan.Zero);
        var request = reader.Page(Source, new(2032, 3, 10), null);
        Assert.Equal("?city=lake-town&family=1&per_page=100&to=2032-04-08", request.Query);
        pages.Bodies[request.PathAndQuery] = Payload([Entry()]);
        var store = new FakeFeed();
        var data = LocalData.Load();
        await new RefreshHandler(store, pages, [reader], data, new Clock(now)).Handle(new(Source), default);
        Assert.Equal(request, Assert.Single(pages.Visits));
        var events = SearchTopics.Include(Verification.Merge([store.Latest!], now), data);
        Assert.Equal([23, 22, 22], events.Select(e => e.Start.UtcDateTime.Hour));
        Assert.All(events, e =>
        {
            Assert.Equal("Spring Lights", e.Title);
            Assert.Equal(0m, e.Price);
            Assert.Equal(TimeSpan.FromHours(3), e.End - e.Start);
            Assert.Equal("Kakiout", e.Provider);
            Assert.Contains("Lights", e.Interests);
            Assert.Equal("https://events.example/lake-town/events/spring-lights-2032", e.Url);
        });
    }

    [Fact]
    public void OnlyUsesTheReferenceHeadingForExactlyThePublishedYears()
    {
        Assert.All(Read(row => row.Remove("references")), x => Assert.Equal("Spring Lights 2032", x.Title));
        Assert.All(Read(row => row["title"]!["en"] = "Spring Lights 2031"),
            x => Assert.Equal("Spring Lights 2031", x.Title));
        var run = Read(row =>
        {
            row["title"]!["en"] = "Spring Lights 2035–2036";
            row["starts_at"] = "2035-12-31T18:00:00-05:00";
            row["ends_at"] = "2036-01-01T21:00:00-05:00";
        });
        Assert.Equal(2, run.Length);
        Assert.All(run, x => Assert.Equal("Spring Lights", x.Title));
    }

    [Theory]
    [InlineData("Daily from 6–9pm except Fridays")]
    [InlineData("Not daily from 6–9pm.")]
    [InlineData("Shuttles available daily from 6–9pm.")]
    [InlineData("Normally daily from 6–9pm.")]
    [InlineData("Selected dates. Daily from 6–9pm.")]
    [InlineData("Saturdays from 6–9pm.")]
    [InlineData("Daily from 7–9pm.")]
    [InlineData("Daily from 6–8pm.")]
    [InlineData("Daily from 6–9.")]
    [InlineData("Open 6–9pm.")]
    public void NeverExpandsUnprovenRecurrences(string description) =>
        Assert.Empty(Read(row => row["practical_info"]!["en"]![0]!["value"] = description));

    [Theory]
    [InlineData("Hours", 3)]
    [InlineData("Opening hours", 3)]
    [InlineData("Light installations", 3)]
    [InlineData("Other displays", 0)]
    [InlineData("Parking", 0)]
    [InlineData("Light display parking", 0)]
    public void OnlyTheProgrammeCanSupplyDailyHours(string label, int count) =>
        Assert.Equal(count, Read(row => row["practical_info"]!["en"]![0]!["label"] = label).Length);

    [Fact]
    public void ExcludesMissingOrConflictingFamilySignalsAndLocations()
    {
        Assert.Empty(Read(row => row.Remove("age_restriction")));
        Assert.Empty(Read(row => row["age_restriction"] = "12+"));
        Assert.Empty(Read(row => row["ticket_status"] = "sold_out"));
        Assert.Empty(Read(row => row["summary"]!["en"] = "Open to ages 12 and older"));
        Assert.Empty(Read(row => row["status"] = "cancelled"));
        Assert.Empty(Read(row => row["attendance_mode"] = "online"));
        Assert.Empty(Read(row => row["family_friendly"] = false));
        Assert.Empty(Read(row => row["url"] = "https://another.example/lake-town/events/spring-lights-2032"));
        Assert.Empty(Read(row => row["venue"]!["city"] = "other"));
        Assert.Empty(Read(row => row["venue"]!["name"]!["en"] = "Other"));
        Assert.Empty(Read(row => row["venue"]!["longitude"] = -79.6));
        Assert.Empty(Read(row => row["starts_at"] = "2032-03-13T18:00:00-04:00"));
        Assert.Empty(Read(row => row["ends_at"] = "2032-12-13T21:00:00-05:00"));
        Assert.Empty(Read(row => row["practical_info"] = null));
        Assert.Empty(reader.Parse(Source, Payload([Entry(), Entry()])));
        Assert.All(Read(row => row["price"]!["min"] = 3), x => Assert.Null(x.Price));
        Assert.All(Read(row => row["price"]!["is_free"] = false), x => Assert.Null(x.Price));
    }

    [Fact]
    public void AcceptsNewVenuesOnlyInsideReviewedBoundsWithConfirmedDuration()
    {
        var item = Entry();
        item["starts_at"] = "2032-03-15T19:00:00-04:00";
        item["venue"]!["name"]!["en"] = "New Theatre";
        item["venue"]!["latitude"] = 43.7;
        item["venue"]!["longitude"] = -79.7;
        item["practical_info"] = null;
        Assert.Empty(reader.Parse(Source, Payload([item])));
        item["duration_minutes"] = 120;
        Assert.Equal("New Theatre", Assert.Single(reader.Parse(Source, Payload([item]))).Venue);
        item["venue"]!["latitude"] = 55;
        Assert.Empty(reader.Parse(Source, Payload([item])));
    }

    [Fact]
    public void PagesOnlyAlongCompleteSequentialResultsAtTheConfiguredCity()
    {
        var rows = Enumerable.Range(0, 100).Select(_ => Entry()).ToArray();
        Assert.Equal("2", reader.NextCursor(Payload(rows, 1, 101)));
        Assert.Null(reader.NextCursor(Payload([Entry()], 2, 101), 2));
        Assert.Null(reader.NextCursor(Payload([])));
        Assert.Throws<InvalidDataException>(() => reader.NextCursor(Payload([Entry()], 1, 2)));
        Assert.Throws<InvalidDataException>(() => reader.NextCursor(Payload([Entry()], 2, 101), 1));
        Assert.Throws<InvalidDataException>(() => reader.NextCursor(Payload(rows, 1, 1201)));
        Assert.Throws<InvalidDataException>(() => reader.Page(Source, new(2034, 6, 1), "2&city=other"));
        Assert.DoesNotContain(Registry.Load().Sources, source => source.Format == "local-kakiout");
    }
}
