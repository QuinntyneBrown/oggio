// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the programme tables reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class ProgrammeTablesTests
{
    private static readonly Source Board = ProgrammeCardTests.Board;
    private const string Url = "https://calendar.example/events/community-day/";
    internal static readonly Source Detail = Board with { Url = new(Url) };
    internal static string Activity(string title = "Birding", string time = "1:15 - 2pm",
        string room = "North hall", string detail = "For the whole family.", string fee = "FREE") =>
        $"<tr><td>{title}</td><td>{time}, {room}</td><td>{fee}</td><td>{detail}</td></tr>";
    internal static string Table(string date, string rows) => $"""
        <div class=collapse_wrap><div class=collapse_top><h4>{date}</h4></div>
        <table><thead><tr><th>What</th><th>Time &amp; Place</th><th>Cost</th><th>Description</th></tr></thead>
        <tbody>{rows}</tbody></table></div>
        """;
    internal static string Page(string first, string last, string highlights = "") => $"""
        <title>Community days 2030</title><meta property="og:title" content="Community days 2030">
        <link rel=canonical href="{Url}">
        <div style="margin-top: 0;"><h1>Community days</h1><p>Sundays Mar 3 and Mar 10</p></div>
        <div class=cpt-page-container><div class=content>
        <section>Community days returns for 2030! Every Sunday from March 3 to March 10.
        Admission is pay what you can. We suggest $10 per family.</section>
        {highlights}
        <section>{Table("March 3", first)}{Table("March 10", last)}</section></div>
        <aside><div class=side_map><div class=txt>Green Centre<br>22 River Way<br>Town</div></div></aside></div>
        <table>{Activity("Shuttle")}</table></html>
        """;
    internal static Listing[] Read(string html) => new AccordionCalendar(LocalData.Load()).Parse(Detail, html).ToArray();

    [Fact]
    public async Task RefreshDiscoversTheProgrammeAndPreservesValidatedTimesWithoutFollowingTickets()
    {
        var clock = new Clock(new(2030, 3, 1, 16, 0, 0, TimeSpan.Zero));
        var catalog = LocalData.Load();
        var store = new FakeFeed();
        var publisher = new Directory();
        var handler = new RefreshHandler(store, publisher, [new AccordionCalendar(catalog)],
            catalog, clock, new CalendarIndex());
        await handler.Handle(new(Board), default);
        var first = Assert.Single(store.Latest!.Listings);
        Assert.Null(first.VerifiedAt);
        Assert.Equal(Url, first.Url);
        Assert.Equal(0, store.Latest.Details?.Failed);
        clock.Advance(TimeSpan.FromHours(3));
        await handler.Handle(new(Board), default);
        var next = Assert.Single(Verification.Merge([store.Latest!], clock.GetUtcNow()));
        Assert.Equal(clock.GetUtcNow(), next.VerifiedAt);
        Assert.Equal([Board.Url, Detail.Url, Board.Url, Detail.Url], publisher.Calls);
    }

    private sealed class Directory : IFetcher
    {
        public List<Uri> Calls { get; } = [];

        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            Calls.Add(source.Url);
            var body = source.Url == Board.Url ? $"""
                <link rel=canonical href="{Board.Url}"><div class=page-container>
                <section><a class=card-link href="{Url}"><div class=card-link_title>Community days</div></a>
                </section></div></html>
                """ : Page(Activity(), Activity("<a href='/tickets/'>Reserve</a>"));
            return Task.FromResult<Download?>(new(body));
        }
    }

    [Fact]
    public void MatchesEachDayToItsOwnProgrammeAcrossDaylightSavingTime()
    {
        var items = Read(Page(Activity(), Activity("Nature walk", "11am - 12:30pm", "Children’s park", "Look for birds.")));
        Assert.Equal(["Birding", "Nature walk"], items.Select(e => e.Title));
        Assert.Equal(new DateTimeOffset(2030, 3, 3, 18, 15, 0, TimeSpan.Zero), items[0].Start);
        Assert.Equal(new DateTimeOffset(2030, 3, 10, 16, 30, 0, TimeSpan.Zero), items[1].End);
        Assert.Equal(TimeSpan.FromMinutes(90), items[1].End - items[1].Start);
        Assert.All(items, e =>
        {
            Assert.Equal(Url, e.Url);
            Assert.Equal("Town", e.Provider);
            Assert.Contains("Pay what you can", e.Audience);
            Assert.Null(e.Price);
        });
    }

    [Fact]
    public void NeedsExplicitFreeAdmissionAndActivityAndDoesNotBorrowAnotherRowsInvitation()
    {
        var rows = Activity("Drawing") + Activity("Extras", fee: "$12") +
            Activity("Cooking", detail: "Bring food.") + Activity("Walk", detail: "Ages 10 and up.");
        var page = Page(rows, "").Replace("Admission is pay what you can. We suggest $10 per family.", "Entry is free.");
        var item = Assert.Single(Read(page));
        Assert.Equal("Drawing", item.Title);
        Assert.Equal(0, item.Price);
        Assert.Empty(Read(page.Replace("Entry is free.", "Entry is free with a ticket.")));
    }

    [Theory]
    [InlineData("2030!", "2031!")]
    [InlineData("Mar 10", "Mar 17")]
    [InlineData("March 10", "March 17")]
    [InlineData("Sundays", "Mondays")]
    [InlineData("Every Sunday", "Every Tuesday")]
    [InlineData("22 River Way", "23 River Way")]
    [InlineData("Green Centre", "Blue Centre")]
    [InlineData("Admission", "Member pricing")]
    [InlineData("margin-top: 0", "display:none")]
    [InlineData("<h4>", "<h4 hidden>")]
    [InlineData("<tr>", "<tr aria-hidden=true>")]
    [InlineData("Time &amp; Place", "Shuttle service")]
    [InlineData("1:15 - 2pm", "1:15 - 2")]
    [InlineData("1:15 - 2pm", "11 - 2pm")]
    [InlineData("1:15 - 2pm", "11:85am - 2pm")]
    [InlineData("1:15 - 2pm", "2pm - 2pm")]
    [InlineData("1:15 - 2pm", "1pm - 2pm or 3pm")]
    [InlineData("For the whole family.", "All ages except children under 4.")]
    [InlineData("For the whole family.", "All ages. Cancelled.")]
    [InlineData("For the whole family.", "Families welcome. Starts at 3pm.")]
    [InlineData("Birding", "Online workshop")]
    [InlineData("Birding", "Birding (weather permitting)")]
    [InlineData("Birding", "Birding <a href='/r'>Sign up</a>")]
    public void RejectsConflictsAndUnclearDetails(string before, string after)
    {
        var page = Page(Activity(), Activity());
        Assert.Contains(before, page);
        Assert.Empty(Read(page.Replace(before, after)));
    }
}
