// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the local program reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;
using Xunit.Abstractions;

namespace Oggio.Tests;

public class LocalProgramTests(ITestOutputHelper output)
{
    private static readonly Source[] Programs = Registry.Load(includeLocal: true).Sources
        .Where(s => s.Format is "local-program" or "local-schema").ToArray();

    private static IEventAdapter Parser(Source source) =>
        source.Format == "local-schema" ? new LocalSchemaAdapter() : new LocalProgramAdapter();

    // Reduced examples only. The optional replay directory holds unmodified local
    // responses for this same week, one per publisher. Never commit publisher HTML.
    private static readonly Dictionary<string, string> Examples = new()
    {
        ["www.torontoballet.ca"] = PerformanceTests.Example
            .Replace("calendar.example/whats-on/", "www.torontoballet.ca/")
            .Replace("Hall,", "Bluma Appel Theatre,"),
        ["theriverwoodconservancy.org"] = EventMenuTests.Announcement
            .Replace("calendar.example/stroll/", "theriverwoodconservancy.org/sessionfest/")
            .Replace("Hall.", "Chappell House."),
        ["christmasfair.ca"] = CalendarTemplateTests.Example
            .Replace("calendar.example/whats-on/", "christmasfair.ca/")
            .Replace("20 Square, Town", "80 Birmingham Street, Etobicoke, ON M8V 3W6")
            .Replace("20+Square%2C+Town", "80+Birmingham+Street%2C+Etobicoke%2C+ON+M8V+3W6")
            .Replace("Hall", "Historic Bell Building Courtyard"),
        ["calendar.trca.ca"] = """
            <link rel=canonical href="https://calendar.trca.ca/event/sessionfest/">
            <script type="application/ld+json">
            {"@type":"Event","name":"Afternoon stroll","startDate":"2026-12-22 13:00:00","endDate":"2026-12-22 14:00:00",
             "eventStatus":"EventScheduled","eventAttendanceMode":"OfflineEventAttendanceMode","description":"All ages.",
             "Location":{"@type":"Place","name":"9550 Pine Valley Dr, Woodbridge ON L4H 4Z2","address":"9550 Pine Valley Dr, Woodbridge ON L4H 4Z2"}}
            </script>
            <div class="wpem-event-title"><h3>Afternoon stroll</h3></div>
            <div class="wpem-single-event-body-content">All ages.</div>
            <div class="wpem-single-event-sidebar-info">
              <span class="wpem-event-date-time-text">2026-12-22 @ 01:00 PM</span>
              <span class="wpem-event-date-time-text">2026-12-22 @ 02:00 PM</span>
              <h3>Location</h3><div>9550 Pine Valley Dr, Woodbridge ON L4H 4Z2</div>
              <h3>Entry Fee</h3><div>Ticket Price: Free</div>
            </div><div class="wpem-venue-name">Kortright Centre for Conservation</div>
            """,
        ["downsviewpark.ca"] = """
            <link rel="canonical" href="https://downsviewpark.ca/events/sessionfest/">
            <h1><span class="field--name-title">Open studio</span></h1>
            <article class="node--type-event node--view-mode-full">
              <div class="field--name-field-event-date field--type-smartdate">
                <div class="start-date-wrapper"><div class="field__item">December 22, 2026 - 1:00pm</div></div>
                <div class="end-date-wrapper"><div class="field__item">December 22, 2026 - 2:00pm</div></div>
              </div>
              <div class="field--name-field-wayfinding-term"><span class="field--name-name">Park</span></div>
              <div class="field--name-body">All ages welcome.</div>
            </article>
            """,
        ["experiencebrampton.ca"] = """
            <link rel="canonical" href="https://experiencebrampton.ca/events/sessionfest/">
            <section class="event-hero">
              <h1>Sunday workshop</h1>
              <time datetime="2034-04-09T13:30:00">Apr 9 • 1:30 - 4 PM</time>
              <a href="/places/centre">The Rose</a>
              <p>For the whole family</p>
            </section>
            """,
        ["burlingtoniq.ca"] = DailyAnswerTests.Guide.Replace("</html>", "")
            .Replace("https://town.example/guide/", "https://burlingtoniq.ca/holiday-events/")
            .Replace("Winter Garden", "Spencer Smith Park").Replace("91 Elm St.", "1400 Lakeshore Rd."),
        ["oakvilledigest.ca"] = """
            <script type="application/ld+json">
            {"@type":"MusicEvent","name":"Oakville Christmas Market & Music Performance",
             "description":"All ages welcome.","url":"/events/123/market/",
             "location":{"name":"Queen Elizabeth Park Community and Cultural Centre"},
             "startDate":"2026-12-19T13:00:00-05:00","endDate":"2026-12-19T17:00:00-05:00",
             "offers":{"price":"0","availability":"https://schema.org/InStock"}}
            </script>
            """,
        ["www.thechristmasstory.ca"] = """
            <title>Home | The Christmas Story</title><meta property="og:description" content="Children welcome. Lasts an hour and 15 minutes.">
            <h6>The Church of the Holy Trinity</h6><li><a href="https://www.canadahelps.org/en/charities/HolyTrinityTO/events/pageant-2026-sat/">Saturday, December 19 @ 4:30 pm</a></li>
            """,
        ["ca.tickets.secondcity.com"] = """
            <script id="__NEXT_DATA__" type="application/json">
            {"props":{"pageProps":{"sellerPage":{"events":[
              {"name":"Rudolph Runs Wild - Toronto","url":"noon","saleStatus":"onSale","locationCity":"Toronto","locationCountry":"CA","locationName":"The Second City Toronto Mainstage","eventType":"SINGLE","attributes":{"show_type":"Kids"},"showStartDate":true,"showStartTime":true,"start":"2026-12-26T17:00:16.254Z"},
              {"name":"Rudolph Runs Wild - Toronto","url":"three","saleStatus":"onSale","locationCity":"Toronto","locationCountry":"CA","locationName":"The Second City Toronto Mainstage","eventType":"SINGLE","attributes":{"show_type":"Kids"},"showStartDate":true,"showStartTime":true,"start":"2026-12-26T20:00:16.254Z"}
            ]}}}}
            </script>
            """,
        ["www.mississauga.ca"] = """
            <h1 class="event-title">Saturday Family Fun at Bradley Museum</h1>
            <div aria-label="Event location"><a>Bradley Museum</a></div>
            <div aria-label="Event age groups"><span class="small">Family</span></div><span class="price-free">Free</span>
            <ul class="recurring-events-schedule"><li><a href="?schedule=42">Saturday December 19, 2026</a><span class="event-time">1:00 p.m. to 4:00 p.m.</span></li></ul>
            """,
        ["downeysfarm.com"] = """
            <meta property="og:site_name" content="Downey's Farm"><h1>Christmas at the Farm</h1>
            <div class="x_elementToProof">Nov 28th – Dec 20th, 2026 | 10am – 3:30pm</div>
            <p>Family-friendly</p><div><div><div class="x_elementToProof">2026 Santa Dates</div></div></div>
            <div><p>Dec 19 &amp; 20</p></div>
            """,
        ["www.rbg.ca"] = """
            <h1>Winter Wonders</h1><ul><li>Location: Hendrie Park (Burlington)</li><li>Time: 5:30 to 10 p.m.</li></ul>
            <p>Child (age 3 to 12)</p><h2>2026 Operational Dates</h2>
            <ul><li><strong>December 19-27</strong></li><li><strong>January 2 to 3</strong></li></ul>
            <p>This activity is NOT available: December 24, 25, 26, 31, January 1.</p>
            """
    };

    private static Listing[] Parse(string host, string from, string to)
    {
        var source = Programs.Single(s => s.Url.Host == host);
        return Parser(source).Parse(source, Examples[host].Replace(from, to) + "</html>").ToArray();
    }

    [Theory]
    [InlineData("oakvilledigest.ca", "InStock", "SoldOut")]
    [InlineData("oakvilledigest.ca", "/events/123/market/", "https://unrelated.example/")]
    [InlineData("ca.tickets.secondcity.com", "onSale", "soldOut")]
    [InlineData("ca.tickets.secondcity.com", "Kids", "Comedy")]
    [InlineData("ca.tickets.secondcity.com", "Toronto Mainstage", "Other Venue")]
    [InlineData("www.thechristmasstory.ca", "Saturday", "Sunday")]
    [InlineData("www.thechristmasstory.ca", "</li>", " SOLD OUT</li>")]
    [InlineData("www.mississauga.ca", ">Family<", ">Adults<")]
    [InlineData("www.mississauga.ca", "?schedule=42", "https://unrelated.example/")]
    [InlineData("downeysfarm.com", "Dec 19 &amp; 20", "Dec 19 &amp; 20 cancelled")]
    public void RejectsContradictions(string host, string from, string to) => Assert.Empty(Parse(host, from, to));

    [Theory]
    [InlineData("CAD", "15.50", true)]
    [InlineData("USD", "22", false)]
    [InlineData("CAD", "0", false)]
    [InlineData("CAD", "-1", false)]
    [InlineData("CAD", "1.555", false)]
    [InlineData("CAD", "\"15.50\"", false)]
    public void PublicSellerMinimumIsNeitherAFlatPriceNorAFreeTicket(string currency, string price, bool valid)
    {
        var results = Parse("ca.tickets.secondcity.com", "\"url\":\"noon\"",
            "\"url\":\"noon\",\"currency\":\"" + currency + "\",\"startingPrice\":" + price);
        var early = results.Single(x => x.Url.EndsWith("/noon", StringComparison.Ordinal));
        Assert.Equal(valid ? new TicketQuote(15.50m, null, null) : null, early.TicketQuote);
        Assert.Null(results.Single(x => x.Url.EndsWith("/three", StringComparison.Ordinal)).TicketQuote);
        Assert.All(results, x => Assert.Null(x.Price));
    }

    [Fact]
    public void KeepsBaseTicketPricesAndDonationsSeparateFromFreeAdmission()
    {
        const string venue = "www.mississauga.ca";
        const string free = """<span class="price-free">Free</span>""";
        const string tickets = """
            <div class=price><span class=label>Tickets start at</span>: <span class=value>$17.25</span>
            <span class=price-comment>+ fees</span></div>
            """;
        var show = Assert.Single(Parse(venue, free, tickets));
        Assert.Null(show.Price);
        Assert.Equal(new TicketQuote(17.25m, null, "fees"), show.TicketQuote);
        Assert.False(show.DonationRequested);
        var byDonation = """<div class=price><span class=label>Admission by donation</span>: <span class=value>$0</span></div>""";
        var entry = Assert.Single(Parse(venue, free, byDonation));
        Assert.Null(entry.Price);
        Assert.True(entry.DonationRequested);
        Assert.Null(entry.TicketQuote);
        foreach (var ambiguous in new[]
        {
            free + tickets, tickets + tickets, tickets.Replace("Tickets start at", "Member prices"),
            tickets.Replace("+ fees", "+ other costs"), tickets.Replace("$17.25", "$0"),
            tickets.Replace("$17.25", "$37.340"), tickets.Replace("$17.25", "$7 - $20"),
            tickets.Replace("$17.25", "US $14.00"), tickets.Replace("+ fees", "+ fees on weekdays")
        })
        {
            var item = Assert.Single(Parse(venue, free, ambiguous));
            Assert.Null(item.Price);
            Assert.Null(item.TicketQuote);
            Assert.False(item.DonationRequested);
        }
    }

    [Fact]
    public void FamilySearchKeepsRecognisedActivitiesAndDiscardsOriginalDescription()
    {
        var source = Programs.Single(s => s.Url.Host == "www.mississauga.ca");
        var catalog = Infrastructure.LocalData.Load();
        var parser = new LocalProgramAdapter(catalog);
        var html = """
            <h1 class="event-title">Afternoon with friends</h1>
            <div aria-label="Event location"><a>Living Arts Centre</a></div>
            <div aria-label="Event age groups"><span class="small">Family</span></div>
            <div class="event-content"><p>Choose a craft project and try table games.</p>
            <p>Explore an exhibition or play outdoor games.</p></div>
            <footer>Bird count</footer>
            <script type="application/ld+json">
            {"@type":"Event","name":"Afternoon with friends","location":{"name":"Living Arts Centre"},
             "startDate":"2033-02-16T16:00","endDate":"2033-02-16T17:00"}
            </script></html>
            """;
        var raw = parser.Parse(source, html);
        var stored = Verification.Check(null, raw, DateTimeOffset.UnixEpoch, catalog);
        var item = Assert.Single(SearchTopics.Include(stored, catalog));
        Assert.Equal(["Board games", "Crafts", "Museums", "Play"], item.Interests.Order(StringComparer.Ordinal));
        Assert.DoesNotContain("Choose a", System.Text.Json.JsonSerializer.Serialize(stored));
    }

    [Theory]
    [InlineData("<h3>Special evening</h3><p>Wednesday, August 17, 2039 at 7 p.m.</p>")]
    [InlineData("<h3>Special evening on Aug 17</h3>")]
    [InlineData("<h3>Special evening</h3><p><time datetime='2039-08-17'>One evening only</time></p>")]
    [InlineData("<h3>Special evening</h3><p>2039-08-17</p>")]
    public void DatedGuestProgrammesDoNotSupplyTopicsForEverySession(string special)
    {
        var source = Programs.Single(s => s.Url.Host == "www.mississauga.ca");
        var catalog = Infrastructure.LocalData.Load();
        var extra = $"""
            <div aria-label="Event categories"><span class="small">Music, Exhibitions</span></div>
            <div class="event-content">
            <p>View an exhibition of vintage instruments from the year 2000.</p>
            <h3>Daily activities</h3><ul><li>Make a craft project.</li></ul>
            {special}
            <p>Live music and a dance workshop.</p><h4>About the artist</h4><p>Known for singing and baking workshops.</p>
            <h3>For visitors</h3><p>Try table games.</p></div>
            """;
        var html = Examples[source.Url.Host] + extra + "</html>";
        var adapter = new LocalProgramAdapter(catalog);
        var raw = adapter.Parse(source, html);
        var stored = Verification.Check(null, raw, DateTimeOffset.UnixEpoch, catalog);
        var item = Assert.Single(SearchTopics.Include(stored, catalog));
        Assert.Equal(["Board games", "Crafts", "Museums"], item.Interests.Order(StringComparer.Ordinal));
        Assert.Equal(0, item.Price);
        Assert.DoesNotContain("Special evening", System.Text.Json.JsonSerializer.Serialize(stored));
    }

    [Fact]
    public void RecurringPerformancesKeepSharedActivityTopics()
    {
        var source = Programs.Single(s => s.Url.Host == "www.mississauga.ca");
        var html = Examples[source.Url.Host] + """
            <div class="event-content"><h2>What to expect</h2>
            <p>Enjoy live music every Saturday.</p><ul><li>Try a dance workshop.</li></ul></div></html>
            """;
        var item = Assert.Single(new LocalProgramAdapter(Infrastructure.LocalData.Load()).Parse(source, html));
        Assert.Contains("Live music", item.Category);
        Assert.Contains("Dancing", item.Category);
    }

    [Fact]
    public void CityAcceptsSingleAndRepeatingAllAgesPerformancesWithMatchingVenues()
    {
        var source = Programs.Single(s => s.Url.Host == "www.mississauga.ca");
        var html = """
            <h1 class="event-title">Amateur dramatics</h1>
            <div aria-label="Event location"><a>Living Arts Centre</a></div>
            <div aria-label="Event age groups"><span class="small">All Ages</span></div>
            <div aria-label="Event categories"><span class="small">Culture, Theatre</span></div>
            <script type="application/ld+json">
            {"@type":"Event","name":"Amateur dramatics","location":{"name":"Living Arts Centre"},
             "startDate":"2034-05-10T16:00","endDate":"2034-05-10T17:00"}
            </script></html>
            """;
        var parser = Parser(source);
        var show = Assert.Single(parser.Parse(source, html));
        Assert.Null(show.Price);
        Assert.Contains("Theatre", show.Tags);
        Assert.Equal("Live music", Assert.Single(parser.Parse(source, html.Replace("Theatre", "Music"))).Category);
        Assert.NotEqual("Live music", Assert.Single(parser.Parse(source, html.Replace("Theatre", "Music, Exhibitions"))).Category);
        Assert.Equal("All Ages", show.Audience);
        Assert.Empty(parser.Parse(source, html.Replace("All Ages", "19+")));
        Assert.Empty(parser.Parse(source, html.Replace("\"Living Arts Centre\"", "\"Bradley Museum\"")));
        Assert.Single(Parse("www.mississauga.ca", ">Family<", ">All Ages<"));
    }

    [Fact]
    public void LocalOnlyAndRejectsIncompleteSchedules()
    {
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == "local-program");
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == "local-schema");
        Assert.False(Assert.Single(Parse("oakvilledigest.ca", "All ages", "Adults only")).FitsAges([7]));
        foreach (var s in Programs)
        {
            var html = Examples[s.Url.Host];
            Assert.Throws<InvalidDataException>(() => Parser(s).Parse(s, html).ToArray());
            Assert.Empty(Parser(s).Parse(s, "<meta name=robots content=noindex>" + html + "</html>"));
        }
        var dates = Parse("www.rbg.ca", "2026", "2026");
        Assert.Throws<InvalidDataException>(() => Parse("www.rbg.ca", "24, 25, 26", "24 through 26"));
        Assert.Equal(2, dates.Count(x => x.Start.Year == 2027));
        Assert.DoesNotContain(dates, x => x.Start.Day is 24 or 25 or 26);
    }

    [Fact]
    public Task FamilyWeekendIngest() =>
        CalendarReplay.Run(Programs, Examples, "OGGIO_PROGRAM", (items, travel, catalog, now, run, runs) =>
        {
            var family = new Household(new()
            {
                ["child1-age"] = ["7"], ["child2-age"] = ["9"], ["child3-age"] = ["11"],
                ["faith"] = ["Catholic"], ["travel"] = ["90"],
                ["adult1-interests"] = ["Theatre", "Animals", "Markets", "Nature walks"]
            }, Place.Find("Mississauga", catalog));
            var days = Schedule.Options(family, items, travel, now, 14, catalog, merged: true).ToArray();
            Listing Match(int day, int hour, int minute, string title, string venue)
            {
                var at = new DateTimeOffset(2026, 12, day, hour, minute, 0, TimeSpan.FromHours(-5));
                return Assert.Single(days[day - 14].Eligible, x => x.Event.Start == at &&
                    x.Event.Title == title && x.Event.Venue == venue).Event;
            }
            var play = Match(19, 16, 30, "The Christmas Story", "The Church of the Holy Trinity");
            Assert.Equal(TimeSpan.FromMinutes(75), play.End - play.Start);
            var market = Match(19, 13, 0, "Oakville Christmas Market & Music Performance", "Queen Elizabeth Park Community and Cultural Centre");
            Assert.Equal(0m, market.Price);
            Assert.Equal(TimeSpan.FromHours(4), market.End - market.Start);
            Assert.Contains("Markets", market.Interests);
            Assert.Contains("Live music", market.Interests);
            Assert.Equal(0m, Match(19, 13, 0, "Saturday Family Fun at Bradley Museum", "Bradley Museum").Price);
            var farm = Match(19, 10, 0, "Christmas at the Farm", "Downey's Farm");
            Assert.Equal(TimeSpan.FromMinutes(330), farm.End - farm.Start);
            foreach (var hour in new[] { 12, 15 })
                Assert.True(Match(26, hour, 0, "Rudolph Runs Wild - Toronto", "The Second City Toronto Mainstage").UnknownEnd);
            Assert.DoesNotContain(days[12].Eligible, x => x.Event.Title == "Winter Wonders");
            var lights = Match(27, 17, 30, "Winter Wonders", "Hendrie Park");
            Assert.Equal(TimeSpan.FromMinutes(270), lights.End - lights.Start);
            var forecast = Schedule.Build(family, items, travel, now, 14, catalog, merged: true);
            Assert.Equal([market.Title, play.Title], forecast[5].Picks.Select(p => p.Title));
            Assert.Equal("Rudolph Runs Wild - Toronto", forecast[12].Picks.First().Title);
            if (run == 1 || run % 50 == 0 || run == runs)
                output.WriteLine($"Pass {run}: {items.Length} listings, all 7 sessions matched. Saturday leads: " +
                    string.Join(", ", days.Where(d => d.Date.DayOfWeek == DayOfWeek.Saturday).Select(d => d.Eligible.First().Event.Title)));
        });
}
