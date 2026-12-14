// Acceptance Test
// Traces to: L2-060
// Description: Assign catalog interests only to mapped Toronto drop-in titles.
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
}
