using Oggio.Application.Discovery;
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
