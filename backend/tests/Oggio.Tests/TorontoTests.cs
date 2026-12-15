// Acceptance Test
// Traces to: L2-056, L2-060
// Description: Assign catalog interests only to mapped Toronto drop-in titles.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class TorontoTests
{
    private static readonly Source Toronto = new("Toronto", "toronto-drop-in", new Uri("https://example.org/schedule"), "America/Toronto", true, "open", new() { ["12"] = new(43.63, -79.42, "Park Centre") });

    [Fact]
    public void OnlyMappedAllAgesSessionsWithExplicitMatchingDatesQualify()
    {
        using var stream = typeof(TorontoTests).Assembly.GetManifestResourceStream("Oggio.Tests.Fixtures.toronto.json")!;
        using var reader = new StreamReader(stream);
        var rows = new TorontoAdapter().Parse(Toronto, reader.ReadToEnd());
        var now = new DateTimeOffset(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);
        var events = Verification.Check(null, rows, now, LocalData.Load());

        Assert.Equal(2, events.Length);
        Assert.All(events, row => Assert.Equal(0, row.Price));
        Assert.Equal("Park Centre", events[0].Venue);
        Assert.Equal(43.63, events[0].Latitude);
        Assert.Equal("https://www.toronto.ca/explore-enjoy/parks-recreation/places-spaces/parks-and-recreation-facilities/location/?id=12", events[0].Url);
        Assert.Equal(now.AddHours(2).AddMinutes(15), events[0].Start);
        Assert.Equal(now.AddHours(3).AddMinutes(55), events[0].End);
        Assert.Contains("Swimming", events[0].Interests);
        Assert.Null(events[0].VerifiedAt);
        Assert.Equal("Leisure Skate", events[1].Title);
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 15, 15, 0, TimeSpan.Zero), events[1].Start);
        Assert.Empty(events[1].Interests);
    }

    [Fact]
    public void PartialResponsesCannotReplaceTheSchedule()
    {
        const string partial = """{"success":true,"result":{"total":12,"records":[]}}""";
        Assert.Throws<InvalidDataException>(() => new TorontoAdapter().Parse(Toronto, partial).ToArray());
    }

    [Fact]
    public void CompactSchedulesMapByNameAndRejectBrokenRowsAndEstimatedTotals()
    {
        string[] columns = ["Age Max", "Course Title", "Location ID", "Age Min", "First Date", "Last Date",
            "DayOftheWeek", "Start Hour", "End Hour", "Start Minute", "End Min"];
        object[] record = ["12", "Shinny: Child with Caregiver", 12, "6", "2026-07-11", "2026-07-11", "Saturday", 10, 11, 30, 45];
        Listing[] Parse(string[] names, object[] row, bool estimated = false)
        {
            var payload = JsonSerializer.Serialize(new
            {
                success = true, result = new
                {
                    records_format = "lists", fields = names.Select(id => new { id }),
                    total = 1, total_was_estimated = estimated, records = new[] { row }
                }
            });
            return new TorontoAdapter().Parse(Toronto, payload).ToArray();
        }

        var session = Assert.Single(Parse(columns, record));
        Assert.Equal(0, session.Price);
        Assert.Equal(TimeSpan.FromMinutes(75), session.End - session.Start);
        Assert.True(session.FitsAges([8]));
        Assert.False(session.FitsAges([]));
        Assert.False(session.FitsAges([3]));
        Assert.Throws<InvalidDataException>(() => Parse(columns, record[..^1]));
        Assert.Throws<InvalidDataException>(() => Parse(columns[..^1], record[..^1]));
        Assert.Throws<InvalidDataException>(() => Parse([.. columns[..^1], "Start Minute"], record));
        Assert.Throws<InvalidDataException>(() => Parse(columns, record, true));

        // The same sport can appear in free drop-ins and reserved sessions.
        // Older responses have no section and must keep their unknown price.
        object[] sport = [record[0], "Soccer", .. record[2..]];
        Assert.Null(Assert.Single(Parse(columns, sport)).Price);
        Assert.Equal(0, Assert.Single(Parse(["Section", .. columns], ["Sports - Drop-In", .. sport])).Price);
        Assert.Null(Assert.Single(Parse([.. columns, "Section"], [.. sport, "Reserve a Spot - Sports"])).Price);
    }

    [Fact]
    public void OnlyAnExplicitlyListedFreeCentreMakesAnUnpricedClassFree()
    {
        var city = Registry.Load().Sources.Single(s => s.Format == "toronto-drop-in");
        var free = city.Venues.Single(p => p.Value.Name == "York Recreation Centre");
        Assert.True(free.Value.FreeDropIns);
        var other = city.Venues.Single(p => p.Value.Name == "Etobicoke Olympium");
        Assert.False(other.Value.FreeDropIns);
        var rows = new[] { free.Key, other.Key }.Select(id => new Dictionary<string, object>
        {
            ["Course Title"] = "Tai Chi", ["Age Min"] = "13", ["Age Max"] = "None", ["Location ID"] = id,
            ["First Date"] = "2026-07-11", ["Last Date"] = "2026-07-11", ["DayOftheWeek"] = "Saturday",
            ["Start Hour"] = 10, ["Start Minute"] = 0, ["End Hour"] = 11, ["End Min"] = 0
        });
        var content = JsonSerializer.Serialize(new { success = true, result = new { total = 2, records = rows } });
        var sessions = new TorontoAdapter().Parse(city, content).ToArray();
        Assert.Equal(0, sessions[0].Price);
        Assert.Null(sessions[1].Price);
    }
}
