// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the companion calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Tests;

public partial class MonthCalendarTests
{
    private const string Area = "https://listings.example/north--families";
    private const string ClassPage = "https://listings.example/shows/spring-C41";
    private const string Street = "8 Pine Street, New City, ON";
    private const string Message = "A 35-minute class for ages 5–9. Sing and dance!";
    private static readonly CompanionCalendar Guide = new(new(Area), "/shows/", "https://listings.example/policy", true);
    private static Source Combined => Calendar with { Series = Calendar.Series! with { Companion = Guide } };
    private static Show Fair => new(Winter, "open-day", "Open Studios & Market",
        "Saturday, December 30<br>– Singing class: 12:15 PM, 1:15 PM and 2:15 PM ($12.50 per child, advance registration required)",
        0);

    private static string Schema(bool full)
    {
        var start = full ? "2034-12-30T12:00:00-05:00" : "2034-12-30";
        var end = full ? "2034-12-30T15:00:00-05:00" : "2034-12-30";
        return $$"""
            <script type="application/ld+json">
            [{"@type":"Event","name":"Open Studio &amp; Market","url":"{{ClassPage}}","description":"{{Message}}",
              "eventAttendanceMode":"https://schema.org/OfflineEventAttendanceMode",
              "eventStatus":"https://schema.org/EventScheduled","startDate":"{{start}}","endDate":"{{end}}",
              "organizer":[{"@type":"Organization","name":"Art Centre"}],
              "location":{"@type":"place","name":"{{Street}}","address":{"addressLocality":"New City"},
                "geo":{"latitude":"43.6101","longitude":"-79.61"}
              }
            }]</script>
            """;
    }

    private static string AreaPage => Schema(false) + $$"""
        <link rel="canonical" href="{{Area}}">
        <div class="sh-eventcard-body">
        <a href="{{ClassPage}}"><h3 class="sh-event-title">Open Studio &amp; Market</h3></a>
        <small class="sh-event-meta sh-event-date">Sat, 30 Dec at 12:00 pm</small>
        <small class="sh-event-meta">{{Street}}</small>
        </div></html>
        """;

    private static string Confirmation => Schema(true) + $$"""
        <link rel="canonical" href="{{ClassPage}}">
        <div class="sh-ev-card"><h1>Open Studio &amp; Market</h1>
        <span class="sh-ev-when">Sat Dec 30 2034 at 12:00 pm to 03:00 pm UTC-05:00</span>
        <div class="sh-ev-host"><span class="nm">Art Centre</span></div></div>
        <article class="sh-ev-article">
        {{Message}} Choose 12:15pm, 1:15pm or 2:15pm. $12.50 per class.
        <p class="sh-ev-venue">{{Street}}</p></article></html>
        """;

    private static CalendarIndexTests.Pages OpenDay()
    {
        var pages = new CalendarIndexTests.Pages();
        pages.Bodies[Calendar.Url.AbsolutePath] = Board(Winter, Fair);
        pages.Bodies[Fair.Path] = Fair.Detail;
        pages.Bodies[Guide.Url.AbsolutePath] = AreaPage;
        pages.Bodies[new Uri(ClassPage).AbsolutePath] = Confirmation;
        return pages;
    }

    [Fact]
    public async Task DoesNotInheritOtherActivitiesFromTheParentEvent()
    {
        var pages = OpenDay();
        pages.Bodies[Fair.Path] = Fair.Detail.Replace("Saturday, December 30<br>", "Saturday, December 30<br>– Board games all morning<br>");
        foreach (var path in new[] { Guide.Url.AbsolutePath, new Uri(ClassPage).AbsolutePath })
            pages.Bodies[path] = pages.Bodies[path].Replace(Message, Message + " Make a craft.");
        var snapshot = (await Refresh(pages, Winter.AddDays(-12), Combined)).Latest!;
        Assert.Equal(3, snapshot.Listings.Length);
        Assert.All(snapshot.Listings, row =>
        {
            var found = ActivitySearch.AfterStorage(row);
            Assert.Contains("Crafts", found.Interests);
            Assert.DoesNotContain("Board games", found.Interests);
        });
    }

    [Fact]
    public async Task CrossCheckOpenDayClassesWithoutUsingFreeParentHoursOrPrice()
    {
        var pages = OpenDay();
        var snapshot = (await Refresh(pages, Winter.AddDays(-12), Combined)).Latest!;
        Assert.Equal([Combined.Url, new Uri(Combined.Url, Fair.Path), Guide.Url, new Uri(ClassPage)], pages.Visits);
        Assert.Equal([12, 13, 14], snapshot.Listings.Select(i => i.Start.Hour));
        Assert.All(snapshot.Listings, item =>
        {
            Assert.Equal("Singing class", item.Title);
            Assert.Equal(15, item.Start.Minute);
            Assert.Equal(TimeSpan.FromMinutes(35), item.End - item.Start);
            Assert.Null(item.Price);
            Assert.Equal(new TicketQuote(12.50m, 12.50m, "per child"), item.TicketQuote);
            Assert.Equal(new Uri(Combined.Url, Fair.Path).AbsoluteUri, item.Url);
            Assert.Equal("Art Centre Inc.", item.Venue);
            Assert.True(item.ChildRequired);
            Assert.True(item.FitsAges([5, 9]));
            Assert.False(item.FitsAges([4, 9]));
            Assert.Contains("advance registration", item.Audience);
            Assert.Contains("Live music", item.Interests);
            Assert.Contains("Dancing", item.Interests);
        });
    }

    [Theory]
    [InlineData("5–9", "19+")]
    [InlineData("1:15pm", "1:45pm")]
    [InlineData("35-minute", "65-minute")]
    [InlineData("35-minute", "short")]
    [InlineData("Choose", "Sold out. Choose")]
    [InlineData("Choose", "Our other class is $4. Choose")]
    [InlineData("$12.50", "$12.51")]
    [InlineData("12:00:00-05:00", "12:00:00-04:00")]
    [InlineData("03:00 pm", "04:00 pm")]
    [InlineData("Art Centre", "Other Studio")]
    [InlineData("EventScheduled", "EventCancelled")]
    [InlineData("43.6101", "43.6201")]
    [InlineData("8 Pine", "1 Pine")]
    [InlineData("Open Studio", "Summer Class")]
    public async Task MissingOrContradictoryConfirmationCannotBecomeAFreeEvent(string before, string after)
    {
        var pages = OpenDay();
        Assert.Contains(before, Confirmation);
        pages.Bodies[new Uri(ClassPage).AbsolutePath] = Confirmation.Replace(before, after);
        var snapshot = (await Refresh(pages, Winter.AddDays(-12), Combined)).Latest!;
        Assert.Equal(4, pages.Visits.Count);
        Assert.Empty(snapshot.Listings);
    }

    [Theory]
    [InlineData("12:00 pm", "02:00 pm")]
    [InlineData("2034-12-30", "2034-12-31")]
    [InlineData("href=\"" + ClassPage, "rel=\"nofollow\" href=\"" + ClassPage)]
    [InlineData(ClassPage, "https://signup.example/shows/buy")]
    [InlineData(ClassPage, "https://listings.example/shows/pay/order")]
    [InlineData(ClassPage, "https://listings.example/shows/title?pass=1")]
    [InlineData("Art Centre", "Not Art Centre")]
    public async Task OnlyOneKnownRelatedEventCanSupplyAnExtraPage(string before, string after)
    {
        var pages = OpenDay();
        Assert.Contains(before, AreaPage);
        pages.Bodies[Guide.Url.AbsolutePath] = AreaPage.Replace(before, after);
        var snapshot = (await Refresh(pages, Winter.AddDays(-12), Combined)).Latest!;
        Assert.Equal(3, pages.Visits.Count);
        Assert.Empty(snapshot.Listings);
    }

    [Theory]
    [InlineData("Saturday", "Thursday")]
    [InlineData("1:15 PM", "1:15")]
    [InlineData("2:15 PM", "4:15 PM")]
    [InlineData("per child", "per family")]
    [InlineData("Singing class", "Online workshop")]
    [InlineData("advance registration required", "early bird discount")]
    public async Task RejectAmbiguousPrimaryBeforeOpeningAnotherCalendar(string before, string after)
    {
        var pages = OpenDay();
        Assert.Contains(before, Fair.Detail);
        pages.Bodies[Fair.Path] = Fair.Detail.Replace(before, after);
        var snapshot = (await Refresh(pages, Winter.AddDays(-12), Combined)).Latest!;
        Assert.Equal(2, pages.Visits.Count);
        Assert.Empty(snapshot.Listings);
    }

    [Fact]
    public async Task ReuseTheIndexEvenWhenUnavailableAndKeepUnrelatedSessions()
    {
        var pages = OpenDay();
        var another = Fair with { Slug = "dance", Title = "Another Open Day" };
        var free = Fair with { Slug = "garden", Title = "Gardening", Description = "Free family planting session" };
        pages.Bodies[Calendar.Url.AbsolutePath] = Board(Winter, Fair, another, free);
        pages.Bodies[free.Path] = free.Detail;
        pages.Bodies[another.Path] = another.Detail;
        pages.Bodies.Remove(Guide.Url.AbsolutePath);
        var snapshot = (await Refresh(pages, Winter.AddDays(-12), Combined)).Latest!;
        Assert.Single(pages.Visits, u => u == Guide.Url);
        Assert.Equal(2, snapshot.Details!.Failed);
        Assert.Equal("Gardening", Assert.Single(snapshot.Listings).Title);
    }

    [Fact]
    public async Task DisabledCompanionDoesNotPublishFreeMarketOrRequestMorePages()
    {
        var pages = OpenDay();
        var source = Combined with { Series = Combined.Series! with { Companion = Guide with { Approved = false } } };
        var snapshot = (await Refresh(pages, Winter.AddDays(-12), source)).Latest!;
        Assert.Equal(2, pages.Visits.Count);
        Assert.Empty(snapshot.Listings);
    }

    [Fact]
    public void RegistryLimitsCompanionToSeparateKnownPublisherAndDetails()
    {
        static Registry Load(CompanionCalendar guide)
        {
            var source = Combined with { Series = Combined.Series! with { Companion = guide } };
            using var json = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(json);
        }
        Assert.Single(Load(Guide).Sources);
        Assert.Throws<InvalidDataException>(() => Load(Guide with { DetailPath = "/" }));
        Assert.Throws<InvalidDataException>(() => Load(Guide with { DetailPath = "/shows/../" }));
        Assert.Throws<InvalidDataException>(() => Load(Guide with { Terms = Calendar.Terms }));
        Assert.Throws<InvalidDataException>(() => Load(Guide with { Url = new Uri(Area + "?x=1") }));
        Assert.Throws<InvalidDataException>(() => Load(Guide with { Url = Calendar.Url, Terms = Calendar.Terms }));
    }
}
