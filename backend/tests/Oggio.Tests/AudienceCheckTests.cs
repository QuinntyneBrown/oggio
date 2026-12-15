// Acceptance Test
// Traces to: L2-051, L2-057
// Description: Verify an audience claim is only bridged by corroborated evidence and is never extended, retained past its deadline or guessed on a cold start.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class AudienceCheckTests
{
    private static readonly Source Board = CalendarIndexTests.Calendar with
    {
        Format = "local-program", Url = new("https://www.mississauga.ca/programmes/")
    };
    private const string Path = "/events/spring/";
    private const string Labels = """
        <div aria-label="Event categories"><span class=small>Arts, Music</span></div>
        <div aria-label="Event age groups"><span class=small>All Ages</span></div>
        <div aria-label="This event is accessible">Accessible</div>
        """;
    private const string Page = """
        <html><head><link rel=canonical href="https://www.mississauga.ca/events/spring/">
        <script type="application/ld+json">{"eventStatus":"EventScheduled"}</script></head>
        <body><main><section class=single-event><h1 class=event-title>Open Studio</h1>
        <div class=event-content><p>Printmaking workshop</p></div>
        <ul class=recurring-events-schedule><li>
          <a href="?eventdate=2032-05-08T12%253A00%253A00&schedule=22">Saturday May 8, 2032</a>
          <span class=event-time>12:00 p.m. to 1:30 p.m.</span></li></ul>
        <aside><div aria-label="Event date">May 8</div><div aria-label="Event time">12 pm</div>
        <div aria-label="Event location"><a>Hall</a></div>
        <div class=price><span class=label>Tickets start at</span>: <span class=value>$8</span></div>
        </aside></section></main></body></html>
        """;
    private static readonly string Complete = Page.Replace("</aside>", Labels + "</aside>");
    private readonly CalendarIndexTests.Pages pages = new();
    private readonly FakeFeed store = new();
    private readonly Clock clock = new(new(2032, 5, 7, 12, 0, 0, TimeSpan.Zero));

    private async Task<FeedSnapshot> Read(string html, int hours = 2, Source? source = null)
    {
        var board = source ?? Board;
        pages.Bodies[board.Url.AbsolutePath] = $"<html><a href='{Path}'>Open Studio</a></html>";
        pages.Bodies[Path] = html;
        if (store.Latest != null) clock.Advance(TimeSpan.FromHours(hours));
        var handler = new RefreshHandler(store, pages, [new LocalProgramAdapter()], LocalData.Load(), clock, new CalendarIndex());
        await handler.Handle(new(board), default);
        return store.Latest!;
    }

    [Fact]
    public async Task CanBridgeOneOmissionWithoutVerifyingOrExtendingAnAgeClaim()
    {
        await Read(Complete);
        var verified = await Read(Complete);
        var check = Assert.Single(verified.Listings).VerifiedAt;
        Assert.Equal(clock.GetUtcNow(), check);
        Assert.DoesNotContain("Printmaking workshop", JsonSerializer.Serialize(verified));
        var retry = await Read(Page);
        var listing = Assert.Single(retry.Listings);
        Assert.Contains("earlier age label", listing.Audience);
        Assert.Null(listing.VerifiedAt);
        Assert.Equal(check!.Value.AddHours(6), retry.Details!.Validators![Path].AudienceUntil);
        var health = FeedHealth.Success(retry, null);
        Assert.Equal(1, health.MissingAudiences);
        Assert.Equal(1, health.EarlierAudiences);
        Assert.Equal("partial", health.Status(clock.GetUtcNow()));
        Assert.Single(Verification.Merge([retry], check.Value.AddHours(6).AddTicks(-1)));
        Assert.Empty(Verification.Merge([retry], check.Value.AddHours(6)));
        Assert.Empty((await Read(Page)).Listings);
        var returned = await Read(Complete);
        Assert.Null(Assert.Single(returned.Listings).VerifiedAt);
        Assert.Equal(0, returned.Details!.MissingAudiences);
    }

    [Fact]
    public async Task SharedIndexEvictsTheTemporaryListingAtTheDeadlineEvenWithUnchangedRevisions()
    {
        await Read(Complete);
        await Read(Complete);
        var snapshot = await Read(Page);
        using var index = new PublicCalendarIndex(clock, new([Board]));
        Task<Listing[]> Get() => index.Read(
            _ => Task.FromResult(new Dictionary<string, DateTimeOffset?> { [snapshot.Source] = snapshot.CheckedAt }),
            (_, _) => Task.FromResult(new[] { snapshot }), default);
        clock.Advance(TimeSpan.FromHours(4) - TimeSpan.FromTicks(1));
        Assert.Single(await Get());
        clock.Advance(TimeSpan.FromTicks(1));
        Assert.Empty(await Get());
    }

    [Theory]
    [InlineData("Printmaking workshop", "Printmaking workshop ages 18+")]
    [InlineData("Open Studio", "Open Studio II")]
    [InlineData("Open Studio", "Open Studio cancelled")]
    [InlineData("1:30 p.m.", "1:15 p.m.")]
    [InlineData("schedule=22", "schedule=25")]
    [InlineData("$8", "$9")]
    [InlineData("EventScheduled", "EventCancelled")]
    [InlineData("canonical", "alternate")]
    [InlineData("<main>", "<main hidden>")]
    [InlineData("</aside>", "<div aria-label='Event age groups'><span class=small>Adults</span></div></aside>")]
    [InlineData("</aside>", "<div aria-label='Event categories'>Music</div></aside>")]
    [InlineData("</aside>", "<div aria-label='Event age groups'></div></aside>")]
    [InlineData("<head>", "<head><meta name=robots content=noindex>")]
    public async Task DifferentOrRestrictedDetailIsNeverRetained(string before, string after)
    {
        await Read(Complete);
        await Read(Complete);
        var modified = Page.Replace(before, after);
        Assert.NotEqual(Page, modified);
        Assert.Empty((await Read(modified)).Listings);
    }

    [Fact]
    public async Task NoColdStartGuessNoSingleObservationAndNoExpiredVerification()
    {
        var initial = await Read(Page);
        Assert.Empty(initial.Listings);
        Assert.Equal(1, initial.Details!.MissingAudiences);
        await Read(Complete);
        Assert.Empty((await Read(Page)).Listings);
        await Read(Complete);
        await Read(Complete);
        Assert.Empty((await Read(Page, 6)).Listings);
    }

    [Fact]
    public async Task ChangedPolicyCannotUseAnOldAudience()
    {
        await Read(Complete);
        await Read(Complete);
        var changed = Board with { Terms = "https://example.org/new-terms" };
        Assert.Empty((await Read(Page, source: changed)).Listings);
    }

    [Fact]
    public async Task NeverRetainAnImminentStartOrRegistrationDeadline()
    {
        await Read(Complete);
        var good = await Read(Complete);
        var item = Assert.Single(good.Listings);
        store.Latest = good with { Listings = [item with { RegisterBy = clock.GetUtcNow().AddHours(5) }] };
        Assert.Empty((await Read(Page)).Listings);

        await Read(Complete);
        clock.Advance(TimeSpan.FromHours(14));
        await Read(Complete);
        Assert.Equal(TimeSpan.FromHours(6), item.Start - clock.GetUtcNow());
        Assert.Empty((await Read(Page)).Listings);
    }

    private sealed class ConditionalPublisher : IFetcher
    {
        public int Requests;
        public Task<Download?> Read(Source source, FeedSnapshot? previous, CancellationToken token)
        {
            if (source.Url == Board.Url)
                return Task.FromResult<Download?>(new($"<html><a href='{Path}'>Open Studio</a></html>"));
            Requests++;
            if (Requests is 2 or 3) Assert.Equal("\"A\"", previous?.Tag);
            else Assert.Null(previous);
            return Task.FromResult<Download?>(Requests switch
            {
                1 => new(Complete, "\"A\""),
                2 => new(null),
                _ => new(Page, "\"B\"")
            });
        }
    }

    [Fact]
    public async Task UnchangedResponseKeepsTheDigestButAnOmissionClearsBothValidators()
    {
        var publisher = new ConditionalPublisher();
        var handler = new RefreshHandler(store, publisher, [new LocalProgramAdapter()], LocalData.Load(), clock, new CalendarIndex());
        foreach (var count in new[] { 1, 1, 1, 0 })
        {
            await handler.Handle(new(Board), default);
            Assert.Equal(count, store.Latest!.Listings.Length);
            clock.Advance(TimeSpan.FromHours(2));
        }
        Assert.Equal(4, publisher.Requests);
    }
}
