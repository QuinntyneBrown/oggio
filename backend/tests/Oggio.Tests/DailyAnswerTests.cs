// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the daily answer reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class DailyAnswerTests
{
    private static readonly Source Feed = new("Example", "local-schema",
        new("https://town.example/guide/"), "America/Toronto", true, "https://town.example/terms/",
        new() { ["Winter Garden"] = new(43.52, -79.68) { Street = "91 Elm St." } }) { SinglePage = true };

    private const string Daily = "From Friday, December 31, 2032 to Sunday, January 2, 2033, from " +
        "3:45 p.m. to midnight daily, at Winter Garden, 91 Elm St. Families are welcome.";
    private const string Question = "When is the Snow Garden?";
    internal const string Guide = $$$$"""
        <script type="application/ld+json">
        {"@graph":[
          {"@type":"FAQPage","mainEntity":[{"@type":"Question","name":"{{{{Question}}}}",
           "@id":"https://town.example/guide/#visit",
           "acceptedAnswer":{"@type":"Answer","text":"{{{{Daily}}}} Please confirm details."}}]},
          {"@type":"Event","name":"Snow Garden","mainEntityOfPage":"https://town.example/guide/",
           "startDate":"2032-12-31","endDate":"2033-01-02","description":"{{{{Daily}}}}",
           "eventStatus":"https://schema.org/EventScheduled","eventAttendanceMode":"OfflineEventAttendanceMode",
           "url":"https://venue.example/details","location":{"@type":"Place","name":"Winter Garden",
            "address":{"streetAddress":"91 Elm St."}}}
        ]}
        </script>
        <main><article id="visit"><h3>{{{{Question}}}}</h3><p>{{{{Daily}}}}</p>
        <p>Please confirm details.</p><a href="https://venue.example/details">More information</a>
        </article></main></html>
        """;

    private static Listing[] Parse(string html) => new LocalSchemaAdapter().Parse(Feed, html).ToArray();

    [Fact]
    public void ExpandsThePublishedIntervalAcrossYearsWithAnAnchorAndNoAssumedPrice()
    {
        var rows = Parse(Guide.Replace("<p>From Friday, December 31", "<p>From Friday, December\u00a031"));
        Assert.Equal(3, rows.Length);
        for (var i = 0; i < rows.Length; i++)
        {
            var start = new DateTimeOffset(2032, 12, 31, 15, 45, 0, TimeSpan.FromHours(-5)).AddDays(i);
            Assert.Equal(start, rows[i].Start);
            Assert.Equal(start.AddHours(8.25), rows[i].End);
            Assert.Equal("https://town.example/guide/#visit", rows[i].Url);
            Assert.Equal("Winter Garden", rows[i].Venue);
            Assert.Equal("Family", rows[i].Audience);
            Assert.Null(rows[i].Price);
        }
    }

    [Fact]
    public void UsesTheLocalWallClockOnBothSidesOfADaylightChange()
    {
        var weekend = Guide.Replace("2032-12-31", "2032-03-13").Replace("2033-01-02", "2032-03-15")
            .Replace("Friday, December 31, 2032", "Saturday, March 13, 2032")
            .Replace("Sunday, January 2, 2033", "Monday, March 15, 2032")
            .Replace("midnight", "7:30 pm");
        var rows = Parse(weekend);
        Assert.Equal([20, 19, 19], rows.Select(r => r.Start.UtcDateTime.Hour));
        Assert.All(rows, r => Assert.Equal(TimeSpan.FromMinutes(225), r.End - r.Start));
        var missingHour = Parse(weekend.Replace("3:45 p.m.", "2:15 a.m."));
        Assert.Equal([13, 15], missingHour.Select(r => r.Start.UtcDateTime.Day));
    }

    [Theory]
    [InlineData("2032-12-31", "2032-12-30")]
    [InlineData("Friday,", "Saturday,")]
    [InlineData("daily", "on weekends")]
    [InlineData("daily", "")]
    [InlineData("midnight", "2 p.m.")]
    [InlineData("midnight", "12 a.m.")]
    [InlineData("3:45", "3:73")]
    [InlineData("EventScheduled", "EventCancelled")]
    [InlineData("OfflineEventAttendanceMode", "OnlineEventAttendanceMode")]
    [InlineData("Families are welcome.", "Visitors are welcome.")]
    [InlineData("Families are welcome.", "Families are welcome. Ages 8+.")]
    [InlineData("Families are welcome.", "Except Sundays. Families are welcome.")]
    [InlineData("Families are welcome.", "All ages. No show January 1.")]
    [InlineData("Families are welcome.", "This is not family friendly.")]
    [InlineData("Please confirm details.", "No children after dark.")]
    [InlineData("Please confirm details.", "The event was rescheduled.")]
    [InlineData("Please confirm details.", "Hours vary on holidays.")]
    [InlineData("Please confirm details.", "Blackout on 2032-12-31.")]
    [InlineData("Please confirm details.", "No sessions on Dec. 31.")]
    [InlineData("Please confirm details.", "Restricted to members.")]
    [InlineData("\"@type\":\"Event\"", "\"@type\":\"Event\",\"eventSchedule\":{\"repeatFrequency\":\"P1W\"}")]
    [InlineData("2033-01-02", "2033-01-02T17:00")]
    [InlineData("2032-12-31", "2032-12-31T13:00")]
    [InlineData("Families are welcome.", "Families are welcome. Opens at noon on holidays.")]
    [InlineData("Please confirm details.", "Registration is closed.")]
    [InlineData("streetAddress", "addressLocality")]
    [InlineData("91 Elm St.", "91 Elm St. East")]
    [InlineData("id=\"visit\"", "id=\"visit\" hidden")]
    [InlineData("<p>From", "<p><s>From</s>")]
    [InlineData("<p>From", "<p>Earlier")]
    [InlineData("<h3>When", "<h3>Where")]
    [InlineData("\"text\":\"From", "\"text\":\"Until")]
    [InlineData("href=\"https://venue", "href=\"https://other")]
    [InlineData("<main>", "<main><div id=visit></div>")]
    [InlineData("<script", "<meta name=robots content=nofollow><script")]
    public void RejectsMissingOrContradictoryEvidence(string before, string after)
    {
        Assert.Contains(before, Guide);
        Assert.Empty(Parse(Guide.Replace(before, after)));
    }
}
