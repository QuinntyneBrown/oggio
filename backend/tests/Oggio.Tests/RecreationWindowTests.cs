// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the recreation window reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class RecreationWindowTests
{
    private static readonly Source City = Registry.Load().Sources.Single(s => s.Format == "toronto-drop-in");

    [Theory]
    [InlineData("Shinny: Child with Caregiver", 0, 12, 6, 12)]
    [InlineData("Shinny: Child with Caregiver", 1, 8, 6, 8)]
    [InlineData("Shinny: Child", 9, 13, 9, 12)]
    [InlineData("Shinny: Child with Caregiver", 1, 5, null, null)]
    [InlineData("Leisure Skate: Child with Caregiver", 0, 12, 6, 12)]
    [InlineData("Leisure Skate: Early Years with Caregiver", 1, 6, 1, 5)]
    [InlineData("Shinny: Youth", 12, 17, 13, 17)]
    [InlineData("Leisure Skate: Youth", 14, 24, 14, 24)]
    [InlineData("Shinny with Family", 5, 11, 5, 11)]
    [InlineData("Leisure Skate", 0, 120, 0, 120)]
    public void SkatingRequiresBothThePublishedBandAndTheLocalAges(
        string title, int min, int max, int? expectedMin, int? expectedMax)
    {
        var provider = City with { Venues = new() { ["1"] = new(43.7, -79.35, "Neighbourhood rink") } };
        var payload = $$$"""
            {"success":true,"result":{"total":1,"records":[
              {"Location ID":1,"Course Title":"{{{title}}}","Age Min":"{{{min}}}","Age Max":"{{{max}}}",
               "First Date":"2030-01-01","Last Date":"2030-01-01","DayOftheWeek":"Tuesday",
               "Start Hour":11,"Start Minute":0,"End Hour":12,"End Min":0}
            ]}}
            """;
        var sessions = new TorontoAdapter().Parse(provider, payload);
        if (expectedMin == null)
        {
            Assert.Empty(sessions);
            return;
        }
        var item = Assert.Single(sessions);
        Assert.Equal(expectedMin, item.MinAge);
        Assert.Equal(expectedMax, item.MaxAge);
    }

    [Fact]
    public void OnlyAnApprovedPolicyCanSupplyAnOmittedLimit()
    {
        var provider = City with { Venues = new() { ["1"] = new(43.7, -79.35, "Neighbourhood pool") } };
        const string payload = """
            {"success":true,"result":{"total":1,"records":[
              {"Location ID":1,"Course Title":"Leisure Swim: Preschool","Age Min":"0","Age Max":"None",
               "First Date":"2030-01-01","Last Date":"2030-01-01","DayOftheWeek":"Tuesday",
               "Start Hour":11,"Start Minute":0,"End Hour":12,"End Min":0}
            ]}}
            """;
        var reader = new TorontoAdapter();
        var item = Assert.Single(reader.Parse(provider, payload));
        Assert.True(item.FitsAges([0, 5]));
        Assert.False(item.FitsAges([3, 6]));
        Assert.False(item.FitsAges([]));
        Assert.Empty(reader.Parse(provider with { Programmes = null }, payload));
        Assert.Empty(reader.Parse(provider, payload.Replace("None", "6")));
        Assert.Empty(reader.Parse(provider, payload.Replace("None", "")));
        Assert.Equal(3, Assert.Single(reader.Parse(provider, payload.Replace("None", "3"))).MaxAge);
    }

    [Fact]
    public void TwoRequestsCoverThirtyDatesWithoutASecondListOfAllowedTitles()
    {
        var first = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1);
        var reader = new TorontoAdapter();
        foreach (var offset in Enumerable.Range(0, 13))
        {
            var start = first.AddMonths(offset);
            DateOnly[] expected = [.. Enumerable.Range(0, 30).Select(start.AddDays)];
            var actual = new List<DateOnly>();
            string? cursor = null;
            for (var page = 1; page <= 2; page++)
            {
                var endpoint = reader.Page(City, start, cursor);
                Assert.Equal(City.Url.GetLeftPart(UriPartial.Path), endpoint.GetLeftPart(UriPartial.Path));
                var fields = Assert.Single(endpoint.Query.TrimStart('?').Split('&'),
                    value => value.StartsWith("fields=", StringComparison.Ordinal));
                Assert.Contains("Section", Uri.UnescapeDataString(fields["fields=".Length..]).Split(','));
                var filters = Assert.Single(endpoint.Query.TrimStart('?').Split('&'),
                    field => field.StartsWith("filters=", StringComparison.Ordinal));
                var criteria = JsonSerializer.Deserialize<Dictionary<string, DateOnly[]>>(
                    Uri.UnescapeDataString(filters["filters=".Length..]))!;
                Assert.Equal("First Date", Assert.Single(criteria).Key);
                Assert.Equal(15, criteria["First Date"].Length);
                actual.AddRange(criteria["First Date"]);
                cursor = reader.NextCursor("", page);
            }
            Assert.Null(cursor);
            Assert.Equal(expected, actual);
        }
        Assert.Throws<InvalidDataException>(() => reader.Page(City, first, "external"));
    }

    [Fact]
    public async Task AnIncompleteSecondWindowCannotReplaceAFreshCalendar()
    {
        var clock = new Clock(new DateTimeOffset(2031, 12, 31, 23, 0, 0, TimeSpan.FromHours(-5)));
        var data = new FakeFeed();
        var reader = new WindowResponses();
        var importer = new RefreshHandler(data, reader, [new TorontoAdapter()], new([], []), clock);
        await Assert.ThrowsAsync<InvalidDataException>(() => importer.Handle(new(City), default));
        Assert.Null(data.Latest);
        Assert.Equal(2, reader.Urls.Count);
        Assert.Contains("2031-12-31", reader.Urls[0].Query);
        Assert.Contains("2032-01-15", reader.Urls[1].Query);
    }

    private sealed class WindowResponses : IFetcher
    {
        public List<Uri> Urls { get; } = [];
        public Task<Download?> Read(Source source, Oggio.Domain.FeedSnapshot? previous, CancellationToken token)
        {
            Urls.Add(source.Url);
            return Task.FromResult<Download?>(new(Urls.Count == 1
                ? """{"success":true,"result":{"total":0,"records":[]}}"""
                : """{"success":true,"result":{"total":1,"records":[]}}"""));
        }
    }
}
