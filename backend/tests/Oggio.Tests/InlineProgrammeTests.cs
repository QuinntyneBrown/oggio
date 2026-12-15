// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the inline programme reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public sealed class InlineProgrammeTests
{
    private static readonly Source Calendar = new("GTA", "local-schema",
        new("https://listings.example/events/"), "America/Toronto", true, "https://listings.example/terms",
        new() { ["Hall"] = new(43.5, -79.7) { Street = "17 Example Drive" } });

    private const string Showing = """
        <article><a href="/events/205/fun/">
          <div><div>Saturday, May 8th</div><div>2:00PM <span>–</span> 4:30PM</div></div>
          <h3>Colour Lab</h3>
          <p>Learn the science behind colour. Ages 7+ $15 per participant.</p>
          <div><span>Hall</span><span>·</span><span>$15</span></div>
        </a></article>
        """;
    private const string Metadata = """
        <script type="application/ld+json">
        {"@type":"ItemList","itemListElement":[{"@type":"ListItem","position":1,"item":{
         "@type":"Event","name":"Colour Lab","startDate":"2032-05-08T14:00:00-04:00",
         "endDate":"2032-05-08T16:30:00-04:00","url":"https://listings.example/events/205/fun/",
         "eventStatus":"https://schema.org/EventScheduled","eventAttendanceMode":"https://schema.org/OfflineEventAttendanceMode",
         "description":"Learn the science behind colour. Ages 7+ $15 per participant.",
         "location":{"@type":"Place","name":"Hall","address":{"streetAddress":"17 Example Drive"}}}}]}
        </script>
        """;
    private static Listing[] Parse(string content) =>
        new LocalSchemaAdapter(LocalData.Load()).Parse(Calendar, content + "</html>").ToArray();

    private const string GameCard = """
        <article class="ev-card"><a href="/events/205/fun/">
          <div><div class="event-badge"><span>May</span>8</div><span class="event-tag">Sports &amp; fitness</span></div>
          <div>
            <h3 class="card-title">Owls vs Lions</h3>
            <p class="event-meta"><span>Sat, May 8 · 2:00 PM</span></p>
            <p class="event-meta">Hall</p>
            <div><span class="ev-foot-price">$16 adults, $8 youth and seniors online (+ HST)</span></div>
          </div>
        </a></article>
        """;

    private static readonly string Game = Metadata.Replace("Colour Lab", "Owls vs Lions")
        .Replace("Learn the science behind colour. Ages 7+ $15 per participant.", "A family-friendly hockey game.");

    [Theory]
    [InlineData("2032-05-08", "May", "8", "Sat", "-04:00", "hockey", "Hockey")]
    [InlineData("2036-02-29", "Feb", "29", "Fri", "-05:00", "basketball", "Basketball")]
    public void CompactCardsConfirmFamilyGamesUsingDisplayedAdmissionAndStructuredHours(
        string date, string month, string day, string weekday, string offset, string sport, string expected)
    {
        var card = GameCard.Replace("May</span>8", $"{month}</span>{day}")
            .Replace("Sat, May 8", $"{weekday}, {month} {day}");
        var data = Game.Replace("2032-05-08", date).Replace("-04:00", offset).Replace("hockey", sport);
        var game = Assert.Single(Parse((card + card + data).Replace("/205/fun/", "/9187/league/")));
        Assert.Equal("Live sports · " + expected, game.Category);
        Assert.True(game.FitsAges([9, 15]));
        Assert.Null(game.Price);
        Assert.Equal(TimeSpan.FromMinutes(150), game.End - game.Start);
        Assert.False(game.UnknownEnd);
    }

    [Theory]
    [InlineData("May</span>8", "May</span>9")]
    [InlineData("Sat,", "Sun,")]
    [InlineData("2:00 PM", "2:30 PM")]
    [InlineData("Hall", "Other hall")]
    [InlineData("Sports &amp; fitness", "Nightlife")]
    [InlineData("$16 adults", "$19 adults")]
    [InlineData("$16 adults, $8 youth", "$8 per person")]
    [InlineData("youth and seniors", "youth ages 16+")]
    [InlineData("Owls vs Lions", "Owls vs Bears")]
    [InlineData("online", "Sold out")]
    [InlineData("online", "Adults only")]
    [InlineData("online", "Virtual event")]
    public void OneConflictingCopyOfACompactCardPreventsAdmission(string oldText, string newText)
    {
        var other = GameCard.Replace(oldText, newText);
        Assert.NotEqual(GameCard, other);
        Assert.Empty(Parse(GameCard + other + Game));
    }

    [Theory]
    [InlineData("family-friendly", "regional")]
    [InlineData("game.", "game for ages 12+.")]
    [InlineData("game.", "game…")]
    [InlineData("hockey", "hockey and basketball")]
    [InlineData("EventScheduled", "EventCancelled")]
    [InlineData("OfflineEventAttendanceMode", "OnlineEventAttendanceMode")]
    [InlineData("17 Example", "44 Other")]
    [InlineData("2032-05-08T16", "2032-05-09T16")]
    [InlineData("eventStatus", "otherStatus")]
    public void CompactAdmissionNeedsCompleteMatchingMetadata(string from, string to)
    {
        var metadata = Game.Replace(from, to);
        Assert.NotEqual(Game, metadata);
        Assert.DoesNotContain(Parse(GameCard + metadata), e => e.FitsAges([9]));
    }

    [Fact]
    public async Task ANewCardFormatReadsOnlyCalendarPagesAndWaitsForScheduledConfirmation()
    {
        var clock = new Clock(new(2032, 5, 7, 12, 0, 0, TimeSpan.Zero));
        var previous = new FeedSnapshot(Calendar.Url.AbsoluteUri, clock.GetUtcNow(), "old", null, [])
            { Mapping = "earlier article layout" };
        var store = new FakeFeed { Latest = previous };
        var pages = new CalendarIndexTests.Pages();
        pages.Bodies["/events/"] = """<a href="?page=2#calendar">More</a></html>""";
        pages.Bodies["/events/?page=2"] = GameCard + GameCard + Game + "</html>";
        var topics = LocalData.Load();
        var handler = new RefreshHandler(store, pages, [new LocalSchemaAdapter(topics)], topics, clock);
        Task<CalendarEstimate> Estimate() =>
            CalendarEstimate.Read([Calendar], store, topics, clock.GetUtcNow(), default);

        Assert.Equal("changed", Assert.Single((await Estimate()).Sources).Reason);
        await handler.Handle(new(Calendar), default);
        Assert.Equal(["/events/", "/events/?page=2"], pages.Visits.Select(u => u.PathAndQuery));
        var item = Assert.Single(store.Latest!.Listings);
        var family = new FamilyQuery("example", new(43.5, -79.7, Calendar.Zone), 1, [9, 15], false, 30,
            [DayOfWeek.Saturday], new(12, 0), new(16, 0), AdmissionPreference.Any, ["Hockey", "Live sports"]);
        var plans = FamilySearch.Find([family, family with { Id = "free", Admission = AdmissionPreference.Free }],
            store.Latest.Listings, new StraightLine(topics), clock.GetUtcNow(), topics);
        Assert.Equal(family.Interests, Assert.Single(plans[0].Options).Interests);
        Assert.Empty(plans[1].Options);
        Assert.Null(item.VerifiedAt);
        Assert.Equal(0, (await Estimate()).RequestLimit);
        Assert.Equal("Not due", await handler.Handle(new(Calendar), default));
        Assert.Equal(2, pages.Visits.Count);

        clock.Advance(TimeSpan.FromHours(2));
        await handler.Handle(new(Calendar), default);
        Assert.Equal(clock.GetUtcNow(), Assert.Single(store.Latest!.Listings).VerifiedAt);
        Assert.Equal(4, pages.Visits.Count);
    }

    [Fact]
    public void ReadsAnAgeQualifiedActivityFromMatchingArticleAndMetadataOnce()
    {
        var item = Assert.Single(Parse(Showing + Showing + Metadata));
        Assert.True(item.FitsAges([7, 11]));
        Assert.False(item.FitsAges([6, 11]));
        Assert.Equal(15, item.Price);
        Assert.Equal("Hall", item.Venue);
        Assert.Equal(TimeSpan.FromMinutes(150), item.End - item.Start);
        Assert.Contains("Science", item.Category);
    }

    [Fact]
    public void DoesNotApplyShortTitleKeywordsToParagraphs()
    {
        var page = (Showing + Metadata).Replace("Learn the science", "A splash of colour! Learn the science");
        var item = Assert.Single(Parse(page));
        Assert.Contains("Science", item.Category);
        Assert.DoesNotContain("Swimming", item.Category);
    }

    [Fact]
    public void DistinguishesFamilySpectatorsFromAdultOnlyGamesAndVariableTicketPrices()
    {
        var game = (Showing + Metadata).Replace("Colour Lab", "Owls vs Lions")
            .Replace("Learn the science behind colour. Ages 7+ $15 per participant.", "Family-friendly hockey. Puck drop at two.")
            .Replace("$15", "$10 adults, $5 youth and seniors online (+ HST)");
        var item = Assert.Single(Parse(game));
        Assert.True(item.FitsAges([14, 17]));
        Assert.Null(item.Price);
        Assert.Contains("Hockey", item.Category);
        Assert.Contains("Live sports", item.Category);
        Assert.DoesNotContain(Parse(game.Replace("hockey.", "hockey. Ages 19+.")), x => x.FitsAges([17]));
        Assert.DoesNotContain(Parse(game.Replace("Family-friendly", "Regional")), x => x.FitsAges([17]));
    }

    [Theory]
    [InlineData("Ages 7+", "Ages 6+")]
    [InlineData("Ages 7+", "Ages 7+ and 12+")]
    [InlineData("Ages 7+", "Ages 7+ months")]
    [InlineData("Saturday", "Thursday")]
    [InlineData("May 8th", "May 9th")]
    [InlineData("2:00PM", "2:30PM")]
    [InlineData("4:30PM", "3:30PM")]
    [InlineData("Hall", "Other hall")]
    [InlineData("/205/", "/202/")]
    [InlineData("Colour Lab", "Another lab")]
    [InlineData("Learn", "Sold out. Learn")]
    public void InconsistentOrRestrictedAdsCannotBroadenTheAudience(string from, string to)
    {
        var changed = Showing.Replace(from, to);
        Assert.NotEqual(Showing, changed);
        Assert.DoesNotContain(Parse(changed + Metadata), x => x.FitsAges([8]));
    }

    [Fact]
    public void ConflictingPricesDoNotBecomeFlatFeesAndLocationsCannotMoveSilently()
    {
        var item = Assert.Single(Parse(Showing.Replace(">$15<", ">$20<") + Metadata));
        Assert.Null(item.Price);
        Assert.DoesNotContain(Parse(Showing + Metadata.Replace("17 Example", "25 Example")), x => x.FitsAges([9]));
        Assert.DoesNotContain(Parse(Showing + Metadata.Replace("Ages 7+", "Adults only")), x => x.FitsAges([9]));
    }

    [Theory]
    [InlineData(" plus HST")]
    [InlineData(" + a booking fee")]
    [InlineData(" and $10 for materials")]
    [InlineData(" for members only")]
    public void DoNotOfferAnUnconditionalPriceWhenAnotherChargeOrConditionIsMentioned(string qualifier)
    {
        var page = Showing.Replace("per participant", "per participant" + qualifier) + Metadata;
        Assert.DoesNotContain(Parse(page), x => x.Price != null);
    }

    [Theory]
    [InlineData("Adults only")]
    [InlineData("Virtual workshop")]
    [InlineData("Ages 8+")]
    public void AVisibleRestrictionCannotBeUndoneByAnUnrestrictedSummary(string restriction)
    {
        var page = Showing.Replace("Ages 7+", restriction) + Metadata.Replace("Ages 7+", "All ages");
        Assert.DoesNotContain(Parse(page), x => x.FitsAges([6]));
    }

    [Fact]
    public void AnAdultMinimumInTheTitleWinsOverTheDescription()
    {
        var page = (Showing + Metadata).Replace("Colour Lab", "Colour Lab (19+)");
        Assert.DoesNotContain(Parse(page), x => x.FitsAges([15]));
    }

    [Fact]
    public void ANewMonthAndYearCanBeReadWithoutAListingIdOrFixedCalendarDate()
    {
        var page = (Showing + Metadata).Replace("Saturday, May 8th", "Wednesday, July 13th")
            .Replace("2032-05-08", "2033-07-13").Replace("/205/fun/", "/8286/archive-lab/")
            .Replace("https://listings.example/events/", "/events/");
        var result = Assert.Single(Parse(page));
        Assert.Equal(new DateTimeOffset(2033, 7, 13, 14, 0, 0, TimeSpan.FromHours(-4)), result.Start);
        Assert.Equal("https://listings.example/events/8286/archive-lab/", result.Url);
        Assert.True(result.FitsAges([8]));
    }
}
