// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the programme card reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class ProgrammeCardTests
{
    internal static readonly Source Board = CalendarIndexTests.Calendar with
    {
        Format = "local-accordion", Credit = "Town",
        Venues = new() { ["Green Centre"] = new(43.7, -79.4) { Street = "22 River Way" } }
    };

    [Fact]
    public void OnlyVisibleSameSiteProgrammeCardsAreEligible()
    {
        static string Card(string href) =>
            $"<a class=card-link href='{href}'><div class=card-link_title>Arts</div></a>";
        var html = $"""
            <link rel=canonical href="{Board.Url}"><div class=page-container>
            <section>{Card("/events/winter/")}{Card("/events/winter/")}
            {Card("/events/spring-programme/")}{Card("/events/old/").Replace("Arts", "Cancelled")}
            {Card("/events/away/").Replace("<a ", "<a rel=nofollow ")}
            {Card("/passes/")}{Card("/events/programme/book/")}
            {Card("https://tickets.example/events/sale/")}{Card("/events/ads/?paid=1")}
            <div hidden>{Card("/events/secret/")}</div><nav>{Card("/events/archive/")}</nav>
            </section></div></html>
            """;
        var index = new CalendarIndex();
        Assert.Equal(["/events/winter/", "/events/spring-programme/"],
            index.Details(Board, html).Select(link => link.Url.AbsolutePath));
        Assert.Throws<InvalidDataException>(() => index.Details(Board, html.Replace("whats-on", "other")));
        Assert.Throws<InvalidDataException>(() => index.Details(Board, "<base href='/'>" + html));
    }

    [Fact]
    public async Task LimitedToOneReviewedVenueAndTwoProgrammeDownloads()
    {
        static Registry Read(Source source) => Registry.Read(new MemoryStream(
            JsonSerializer.SerializeToUtf8Bytes(new Registry([source]))));
        var source = Assert.Single(Read(Board).Sources);
        var cost = await CalendarEstimate.Read([source], new FakeFeed(), LocalData.Load(),
            DateTimeOffset.UnixEpoch, default);
        Assert.Equal(3, cost.PageLimit);
        Assert.Throws<InvalidDataException>(() => Read(Board with { DetailPath = "/" }));
        Assert.Throws<InvalidDataException>(() => Read(Board with { Venues = CalendarIndexTests.Calendar.Venues }));
        Assert.Throws<InvalidDataException>(() => Read(Board with { DetailPath = null }));
        Assert.Throws<InvalidDataException>(() => Read(Board with { DetailSuffixes = ["winter"] }));
    }
}
