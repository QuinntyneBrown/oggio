// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the artsdata reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class ArtsdataTests
{
    private static readonly ArtsdataAdapter Adapter = new(Infrastructure.LocalData.Load());
    private static readonly Source Canadian = new("Canada", "artsdata", new("https://query.artsdata.ca/query"),
        "America/Toronto", true, "https://docs.artsdata.ca/architecture/overview.html",
        new() { ["K11-1"] = new(49.27, -123.25, "Centre"), ["K11-2"] = new(45.4, -75.7, "Theatre") });

    private static Dictionary<string, object> Row(string name = "Festival &amp; choir", string start = "2026-07-11T18:30:00",
        string venue = "K11-1", string city = "Vancouver BC", string lang = "en") => new()
    {
        ["name"] = new Dictionary<string, string> { ["value"] = name, ["xml:lang"] = lang },
        ["kg"] = new { value = "http://kg.artsdata.ca/resource/" + venue },
        ["city"] = new { value = city },
        ["start"] = new { value = start },
        ["url"] = new { value = "https://venue.example/event" }
    };

    private static string Document(params Dictionary<string, object>[] rows) =>
        JsonSerializer.Serialize(new { results = new { bindings = rows } });

    [Fact]
    public void QueryIsBoundToTheRegisteredPublicEndpointAndCountLimit()
    {
        var endpoint = Adapter.Page(Canadian, new DateOnly(2026, 7, 10), null);
        Assert.Equal(Canadian.Url.GetLeftPart(UriPartial.Path), endpoint.GetLeftPart(UriPartial.Path));
        var query = Uri.UnescapeDataString(endpoint.Query);
        Assert.Contains("NOW()", query);
        Assert.Contains("VALUES ?kg { ad:K11-1 ad:K11-2 }", query);
        Assert.DoesNotContain("Centre", query);
        var unsafeIds = Canadian with { Venues = new() { ["K11-1 } LIMIT 1 #"] = new(0, 0) } };
        Assert.Throws<InvalidDataException>(() => Adapter.Page(unsafeIds, default, null));
        Assert.Contains("LIMIT 3501", query);
        Assert.Null(Adapter.NextCursor("{}"));
        var truncated = Document(Enumerable.Repeat(new Dictionary<string, object>(), 3501).ToArray());
        Assert.Throws<InvalidDataException>(() => Adapter.Parse(Canadian, truncated).ToArray());
        Assert.Throws<KeyNotFoundException>(() => Adapter.Parse(Canadian, "{}").ToArray());
    }

    [Fact]
    public void ResolvesVenueTimeDeduplicatesLanguagesAndRetainsOtherShowtimes()
    {
        var fr = Row("Festival et chorale", lang: "fr");
        var en = Row();
        var second = Row(start: "2026-07-12T03:30:00Z");
        foreach (var row in new[] { fr, en, second }) row["free"] = new { value = "true" };
        var items = Adapter.Parse(Canadian, Document(fr, en, Row("Festival &amp; choir - balcony"), second)).ToArray();
        Assert.Equal(2, items.Length);
        Assert.Equal("Festival & choir", items[0].Title);
        Assert.Equal("Centre", items[0].Venue);
        Assert.Equal(new DateTimeOffset(2026, 7, 12, 1, 30, 0, TimeSpan.Zero), items[0].Start);
        Assert.True(items[0].UnknownEnd);
        Assert.Equal(new DateTimeOffset(2026, 7, 12, 7, 0, 0, TimeSpan.Zero), items[0].End);
        Assert.True(items[0].FitsAges([]));
        Assert.False(items[0].FitsAges([8]));
        Assert.Null(items[0].Price);
        Assert.Equal(0, items[1].Price);
        Assert.Equal(items[0].Start.AddHours(2), items[1].Start);
    }

    [Fact]
    public void DoesNotOverrideCancellationAndRejectsInvalidTimesPlacesOrLinks()
    {
        var cancelled = Row();
        cancelled["status"] = new { value = "http://schema.org/EventCancelled" };
        Assert.Empty(Adapter.Parse(Canadian, Document(cancelled, Row())));
        Assert.Empty(Adapter.Parse(Canadian, Document(Row("Concert annulé"), Row("Tickets sold out"),
            Row(venue: "K11-999"), Row(city: "Ottawa"), Row(city: "Unknown"), Row(start: "2026-07-11"),
            Row(start: "2026-02-31T10:00:00"), Row(start: "2026-07-11T09:00:00+99:99"))));
        foreach (var (key, value) in new[]
        {
            ("end", "2026-07-11T17:30:00"), ("end", "invalid"), ("url", "https://example.org@local.test/"),
            ("url", "http://example.org"), ("url", "https://localhost/test"), ("kg", "https://other.test/K11-1"),
            ("mode", "http://schema.org/OnlineEventAttendanceMode")
        })
        {
            var row = Row();
            row[key] = new { value };
            Assert.Empty(Adapter.Parse(Canadian, Document(row)));
        }
    }

    [Fact]
    public void ResolvesRegionalClocksAndRejectsMismatchedMunicipalities()
    {
        var eastern = Canadian with { Venues = new() { ["K11-1"] = new(45.95, -66.67, "Stage") } };
        var item = Assert.Single(Adapter.Parse(eastern, Document(Row(city: "Fredericton"))));
        Assert.Equal(new DateTimeOffset(2026, 7, 11, 21, 30, 0, TimeSpan.Zero), item.Start);
        Assert.Empty(Adapter.Parse(eastern, Document(Row(city: "Moncton"))));
        Assert.Empty(Adapter.Parse(eastern, Document(Row(city: "Québec"))));
    }

    [Fact]
    public void RequiresClearAgeEvidenceEvenForFamilyTitles()
    {
        var source = Row("All ages summer fair", venue: "K11-2", city: "Ottawa");
        source["end"] = new { value = "2026-07-11T19:30:00-04:00" };
        var item = Assert.Single(Adapter.Parse(Canadian, Document(source)));
        Assert.True(item.FitsAges([4]));
        Assert.False(item.UnknownEnd);
        Assert.Equal(TimeSpan.FromHours(1), item.End - item.Start);
        source["age"] = new { value = "18+" };
        Assert.False(Assert.Single(Adapter.Parse(Canadian, Document(source))).FitsAges([4]));
    }
}
