// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the performance reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class PerformanceTests
{
    private static readonly Source Calendar = CalendarIndexTests.Calendar with { Format = "local-program", DetailPath = null };
    internal const string Example = """
        <link rel="canonical" href="https://calendar.example/whats-on/">
        <main>
          <section><h1>Paper Moons</h1>
            <p>June 12–13, 2033<br>Hall, Downtown</p>
            <p>Original ballet with live music</p></section>
          <section><p>Performances sold out in 2032.</p></section>
          <section>
            <div><div><h3>Sunday, June 12</h3></div><div><p>2:00 PM Performance</p></div>
              <a href="https://tickets.example/summer-06-12-2033/event/a">Buy tickets</a></div>
            <h2>The 2033 Season</h2><p>Hall, Arts Centre</p>
            <div><h3>Mon, Jun 13</h3><p>7:30 PM Show</p>
              <a href="https://tickets.example/summer-06-13-2033/event/b">Tickets</a></div>
          </section>
          <section><p>Opened in June 2029, and its first performances sold out.</p></section>
          <section><ul><li><strong>Audience</strong>: for the whole family</li>
            <li>Running time: approximately two hours</li></ul></section>
        </main>
        """;

    private static Listing[] Shows(string page)
    {
        var catalog = Infrastructure.LocalData.Load();
        var results = new LocalProgramAdapter(catalog).Parse(Calendar, page + "</html>");
        return Verification.Check(null, results, DateTimeOffset.UnixEpoch, catalog);
    }

    [Fact]
    public void ReadsMultipleLocalPerformancesAndKeepsOnlyTheOrganiserLinkAndRecognisedGenres()
    {
        var current = Shows(Example);
        Assert.Equal([18, 23], current.Select(x => x.Start.UtcDateTime.Hour));
        Assert.All(current, item =>
        {
            Assert.Equal(Calendar.Url.AbsoluteUri, item.Url);
            Assert.True(item.UnknownEnd);
            Assert.Contains("Dancing", item.Interests);
            Assert.Contains("Live music", item.Interests);
            Assert.Null(item.Price);
            Assert.Empty(item.Tags);
        });
        var next = Shows(Example.Replace("2033", "2034").Replace("Mon,", "Tue,")
            .Replace("Sunday", "Monday").Replace("Paper Moons", "Another Stage"));
        Assert.Equal(2, next.Length);
        Assert.All(next, x => Assert.Equal("Another Stage", x.Title));
    }

    [Theory]
    [InlineData("2032", "2033")]
    [InlineData("2032", "2037")]
    [InlineData("sold out in 2032", "sold out")]
    [InlineData("Paper Moons", "Paper Moons cancelled")]
    [InlineData("Buy tickets", "Tickets sold out")]
    [InlineData("whole family", "whole family, ages 11+")]
    [InlineData("whole family", "dance class")]
    [InlineData("The 2033", "The 2034")]
    [InlineData("Hall, Downtown", "House, Downtown")]
    [InlineData("Hall, Arts Centre", "Other, Arts Centre")]
    [InlineData("12–13", "12–12")]
    [InlineData("Mon,", "Sat,")]
    [InlineData("06-13", "06-14")]
    [InlineData("2:00 PM", "20:00 PM")]
    [InlineData("https://tickets", "http://tickets")]
    public void RejectsCurrentSaleWarningsAndInconsistentPerformances(string from, string to) =>
        Assert.Empty(Shows(Example.Replace(from, to)));
}
