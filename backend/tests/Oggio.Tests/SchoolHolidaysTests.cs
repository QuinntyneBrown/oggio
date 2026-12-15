// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the school holidays reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class SchoolHolidaysTests
{
    private static readonly SchoolCalendar School = new("City", new("https://example.org/schools"), true,
        "https://example.org/terms", "Ministry", "School holidays", 9, 6, 5);
    private static readonly TimeOnly Release = new(15, 45);
    private const string Matrix = """
        <html><body>
        <h2>Days of instruction</h2><table><tr><td>180</td></tr></table>
        <h2>School <strong>holidays</strong></h2>
        <table><thead><tr><th>Holidays</th><th>2030–31 school&nbsp;year</th>
            <th>2031/2032 school year</th></tr></thead>
        <tbody>
        <tr><td>Recess</td><td>December 23 to January 3</td><td>December&nbsp;22 to January 2</td></tr>
        <tr><td>Day off</td><td>February 28</td><td>February 29</td></tr>
        </tbody></table>
        <h2>Other holidays</h2><table><tr><td>July 1</td></tr></table>
        </body></html>
        """;

    private sealed class Fetch : IFetcher
    {
        public int Calls { get; private set; }
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            Calls++;
            Assert.Equal(School.Url, source.Url);
            Assert.Equal(School.Terms, source.Terms);
            Assert.Null(previous);
            return Task.FromResult<Download?>(new(Matrix));
        }
    }

    [Fact]
    public async Task FetchesOnlyAnApprovedPublicTableOnceAndWritesAReusableLocalPlan()
    {
        var fetch = new Fetch();
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            SchoolHolidays.Read(fetch, School with { Approved = false }, Release, default));
        Assert.Equal(0, fetch.Calls);
        var result = await SchoolHolidays.Read(fetch, School, Release, default);
        Assert.Equal(1, fetch.Calls);
        var json = result.Json();
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var plan = FamilyAvailability.Read(input, []);
        Assert.Equal(new LocalDates(new(2030, 9, 1), new(2032, 8, 31)), plan.Coverage);
        Assert.Equal("Ministry https://example.org/schools", plan.Attribution);
        var rule = Assert.Single(plan.Rules);
        Assert.Equal(5, rule.MinAge);
        Assert.Equal(Release, rule.ReadyAt);
        Assert.Null(rule.Families);
        Assert.NotNull(rule.Except);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday], rule.Days);
        Assert.Equal([
            new LocalDates(new(2030, 12, 23), new(2031, 1, 3)),
            new LocalDates(new(2031, 2, 28), new(2031, 2, 28)),
            new LocalDates(new(2031, 7, 1), new(2031, 8, 31)),
            new LocalDates(new(2031, 12, 22), new(2032, 1, 2)),
            new LocalDates(new(2032, 2, 29), new(2032, 2, 29)),
            new LocalDates(new(2032, 7, 1), new(2032, 8, 31))], rule.Except);
    }

    [Fact]
    public void LocalGuidesAreKeptOutOfScheduledEventFeeds()
    {
        var registry = Registry.Load(includeLocal: true);
        Assert.NotEmpty(registry.SchoolCalendars);
        Assert.Empty(Registry.Load().SchoolCalendars);
        foreach (var policy in registry.SchoolCalendars)
            Assert.DoesNotContain(registry.Sources, s => s.Url == policy.Url);
    }

    [Fact]
    public void RequiresUnambiguousReviewedConfigurationAndCrossYearTerms()
    {
        var sources = Registry.Load().Sources.Take(1).ToArray();
        static void Reject(Source[] feeds, params SchoolCalendar[] guides)
        {
            using var data = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry(feeds) { SchoolCalendars = guides }));
            Assert.Throws<InvalidDataException>(() => Registry.Read(data));
        }
        Reject(sources, School, School with { Region = "CITY" });
        Reject(sources, School with { Heading = "" });
        Reject(sources, School with { LastMonth = 8 });
        Reject(sources, School with { MinAge = 18 });
        Reject(sources, School with { Terms = "http://example.org" });
        Reject(sources, School with { Url = new("https://localhost/days") });
        Reject(sources, School with { Url = new("https://example.org/days?input=123") });
    }

    [Theory]
    [InlineData("</html>", "")]
    [InlineData("<html>", "<html><head><meta name=robots content=noindex></head>")]
    [InlineData("<html>", "<html><head><meta name=robots content=nofollow></head>")]
    [InlineData("School <strong>", "Office <strong>")]
    [InlineData("2030–31", "2030–32")]
    [InlineData("2030–31", "2029-30")]
    [InlineData("<td>February 29</td>", "")]
    [InlineData("February 29", "February 30")]
    [InlineData("February 28", "February 29")]
    [InlineData("February 28", "July 4")]
    [InlineData("February 28", "January 3")]
    [InlineData("February 28", "February 28 to February 27")]
    [InlineData("February 28", "February 28 to March 31")]
    [InlineData("Day off", "Recess")]
    [InlineData("Day off", "")]
    [InlineData("<h2>Other holidays</h2>", "")]
    [InlineData("<td>Recess", "<td colspan=2>Recess")]
    public void RejectsIncompleteRestrictedOrAmbiguousCalendars(string from, string to) =>
        Assert.Throws<InvalidDataException>(() => SchoolHolidays.Parse(School, Matrix.Replace(from, to), Release));
}
