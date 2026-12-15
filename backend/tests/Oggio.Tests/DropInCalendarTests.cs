// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the drop in calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class DropInCalendarTests
{
    private static readonly Source Board = new("Sample", "local-drop-in", new Uri("https://calendar.example.org/local/"),
        "America/Toronto", true, "https://calendar.example.org/terms", new() { ["Town Hall"] = new(43.6, -79.5) });

    private static string Page(string label, string details) => $$"""
        <html><h1>Town Hall</h1><p class="trust"><b>Last checked: 2029-01-18</b></p>
        <section class="day" id="d-2029-01-23"><ul><li class="session">
          <p class="s-time"><b><bdi>11:40 am</bdi></b><span>to <bdi>12:15 pm</bdi></span></p>
          <p class="s-title">Future Shapes <span class="tag">{{label}}</span></p>
          <p class="s-meta">{{details}}</p><a href="https://provider.example.org/" class="s-go">Visit</a>
        </li></ul></section></html>
        """;

    [Fact]
    public void ReadsNewDatesAcrossYearBoundariesAndUsesLocalTimeAfterTheClockChanges()
    {
        var reader = new DropInCalendar();
        var first = new DateOnly(2027, 12, 27);
        foreach (var week in new[] { first, first.AddYears(1), new(2028, 2, 24), new(2029, 3, 7), new(2030, 11, 1) })
        {
            var day = week.AddDays(5);
            var label = day.ToString("dddd, MMMM d", System.Globalization.CultureInfo.InvariantCulture);
            var html = Page("Family", "Ages 3 to 6")
                .Replace("2029-01-18", week.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
                .Replace("2029-01-23", day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
                .Replace("<ul>", $"<h3>{label}</h3><ul>");
            var session = Assert.Single(reader.Parse(Board, html));
            var start = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(session.Start, Board.Zone);
            Assert.Equal(day.ToDateTime(new(11, 40)), start.DateTime);
            Assert.Equal(TimeSpan.FromMinutes(35), session.End - session.Start);
            Assert.Empty(reader.Parse(Board, html.Replace(label, "Friday, January 1")));
        }
    }

    [Fact]
    public void ChecksVisibleDayAndTimesAndRejectsAmbiguousOrWithdrawnDates()
    {
        var reader = new DropInCalendar();
        var html = Page("Kids", "Ages 8 to 12").Replace("2029-01-23", "2029-01-20")
            .Replace("<ul>", "<h3>Saturday, January 20 <span class=badge>Weekend</span></h3><ul>");
        Assert.Single(reader.Parse(Board, html));
        Assert.Empty(reader.Parse(Board, html.Replace("Saturday", "Sunday")));
        Assert.Empty(reader.Parse(Board, html.Replace("January 20", "January 21")));
        Assert.Empty(reader.Parse(Board, html.Replace("Weekend", "Cancelled")));
        Assert.Empty(reader.Parse(Board, html.Replace("<h3>", "<h3 hidden>")));
        Assert.Empty(reader.Parse(Board, html.Replace("<ul>", "<h3>Monday, January 22</h3><ul>")));
        Assert.Empty(reader.Parse(Board, html.Replace("</html>", "<section class=day id=d-2029-01-20></section></html>")));
        Assert.Empty(reader.Parse(Board, html.Replace("<bdi>", "<bdi hidden>")));
        Assert.Empty(reader.Parse(Board, html.Replace("<li ", "<li aria-hidden=true ")));
        Assert.Empty(reader.Parse(Board, html.Replace("<ul>", "<ul hidden>")));
        Assert.Throws<InvalidDataException>(() => reader.Read(Board, html.Replace("<b>Last", "<b hidden>Last")));
        Assert.Throws<InvalidDataException>(() => reader.Read(Board, html.Replace("<b>Last", "<b>Earlier</b><b>Last")));
    }

    [Fact]
    public void ChecksOneVisibleAddressAndHeadingForAStandaloneVenue()
    {
        var source = Board with { Venues = new() { ["Town Hall"] = new(43.6, -79.5) { Street = "9 West Ave" } } };
        const string address = "<p class=visit-a>9 West Ave, Door 4, City</p>";
        var schedule = Page("Family", "36 months to 6 years · Free").Replace("</h1>", "</h1>" + address);
        var reader = new DropInCalendar();
        var preschool = Assert.Single(reader.Parse(source, schedule));
        Assert.Equal((3, 6, "Town Hall"), (preschool.MinAge, preschool.MaxAge, preschool.Venue));
        Assert.Empty(reader.Parse(source, schedule.Replace("9 West Ave", "19 West Ave")));
        Assert.Empty(reader.Parse(source, schedule.Replace("9 West Ave", "9 West Avenue")));
        Assert.Empty(reader.Parse(source, schedule.Replace("Town Hall", "Town Library")));
        Assert.Empty(reader.Parse(source, schedule.Replace("class=visit-a", "hidden class=visit-a")));
        Assert.Empty(reader.Parse(source, schedule.Replace(address, address + address)));
        Assert.Empty(reader.Parse(source, schedule.Replace(address, address + "<h1>Annex</h1>")));
        Assert.Empty(reader.Parse(source, schedule.Replace("36 months", "<a class=venue href='/else/'>Town Hall</a> · 36 months")));
        Assert.Throws<InvalidDataException>(() => reader.Parse(source, schedule.Replace(address, "")));
    }

    [Fact]
    public void SharedCalendarConfirmsTheExactAddressAndLinkBeforeUsingTravelEstimates()
    {
        var board = Board with { Venues = new() { ["Town Hall"] = new(43.6, -79.5) { Street = "16 Civic Road" } } };
        var rows = Page("Family", "<a class='venue' href='/places/hall/'>Town Hall</a> · Ages 0 to 6 · Free")
            .Replace("<h1>Town Hall", "<h1>Town Directory");
        const string card = """
            <a class="place" href="https://calendar.example.org/places/hall/">
                <span class="place-t">Town Hall</span>
                <span class="place-a">16 Civic Road, Unit 4, Town</span>
            </a>
            """;
        var reader = new DropInCalendar();
        string With(string location) => rows.Replace("</html>", location + "</html>");
        var entry = Assert.Single(reader.Parse(board, With(card)));
        Assert.Equal("Town Hall", entry.Venue);
        Assert.Equal(43.6, entry.Latitude);
        Assert.EndsWith("#d-2029-01-23", entry.Url);
        Assert.Empty(reader.Parse(board, With(card.Replace("16 Civic Road", "160 Civic Road"))));
        Assert.Empty(reader.Parse(board, With(card.Replace("16 Civic Road", "16 Civic Road West"))));
        Assert.Empty(reader.Parse(board, With(card.Replace("Town Hall", "City Hall"))));
        Assert.Empty(reader.Parse(board, With(card.Replace("places/hall", "places/office"))));
        Assert.Empty(reader.Parse(board, With(card.Replace("calendar.example", "another.example"))));
        Assert.Empty(reader.Parse(board, With(card + card)));
        Assert.Empty(reader.Parse(board, With(card).Replace("href='/places/hall/'", "")));
        Assert.Throws<InvalidDataException>(() => reader.Parse(board, rows));
    }

    [Theory]
    [InlineData("Unnumbered road")]
    [InlineData("160")]
    [InlineData("22 Maple\nDrive")]
    [InlineData(" 22 Maple Drive")]
    public void RequiresATestableStreet(string street)
    {
        var board = Board with { Venues = new() { ["Town Hall"] = new(43.6, -79.5) { Street = street } } };
        using var data = new MemoryStream(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Registry([board])));
        Assert.Throws<InvalidDataException>(() => Registry.Read(data));
    }

    [Fact]
    public void OnlyActualSwimmingActivitiesUseReviewedPoolLimits()
    {
        var board = Board with { PoolSupervision = new(new("https://pool.example/entry"), [new(5, 2)]) };
        var html = Page("Family", "Ages 0 to 6").Replace("Future Shapes", "Pool Party");
        var reader = new DropInCalendar();
        Assert.Null(Assert.Single(reader.Parse(board, html)).Supervision);
        var item = Assert.Single(reader.Parse(board, html.Replace("class=\"session\"", "class=\"session cat-swim\"")));
        Assert.Equal(board.PoolSupervision, item.Supervision);
    }

    [Fact]
    public void RequiresOrderedNonzeroBoundedPoolLimitsWithEvidence()
    {
        static Registry Validate(Source source)
        {
            using var stream = new MemoryStream(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(stream);
        }
        var city = Registry.Load().Sources.Single(s => s.Format == "toronto-drop-in");
        var policy = city.PoolSupervision!;
        Assert.Equal(2, policy.PlanFor([3, 5, 7]));
        Assert.Throws<InvalidDataException>(() => Validate(city with { PoolSupervision = policy with { Bands = [] } }));
        Assert.Throws<InvalidDataException>(() => Validate(city with { PoolSupervision = policy with { Bands = [new(7, 0)] } }));
        Assert.Throws<InvalidDataException>(() => Validate(city with { PoolSupervision = policy with { Bands = [new(7, 4), new(3, 2)] } }));
        Assert.Throws<InvalidDataException>(() => Validate(city with { PoolSupervision = policy with { Evidence = new("http://example.org") } }));
    }

    [Theory]
    [InlineData("Ages 0 to 6", 0, 6)]
    [InlineData("Birth to 12 months", 0, 0, 12)]
    [InlineData("Birth to 18 months", 0, 0, 18)]
    [InlineData("Birth to 36 months", 0, 2, 36)]
    [InlineData("36 to 48 months", 3, 3)]
    [InlineData("12 months to 6 years", 1, 6)]
    [InlineData("Ages 10 to 17", 10, 17)]
    public void UsesThePublisherDayVisibleTimesAndExplicitAgeRange(string ages, int low, int high, int? limit = null)
    {
        var (items, stamp) = new DropInCalendar().Read(Board, Page("Family", ages + " <i>·</i> Free"));
        var one = Assert.Single(items);
        Assert.Equal(new DateTimeOffset(2029, 1, 18, 5, 0, 0, TimeSpan.Zero), stamp);
        Assert.Equal(new DateTimeOffset(2029, 1, 23, 16, 40, 0, TimeSpan.Zero), one.Start);
        Assert.Equal(TimeSpan.FromMinutes(35), one.End - one.Start);
        Assert.Equal("Future Shapes", one.Title);
        Assert.Equal(low, one.MinAge);
        Assert.Equal(high, one.MaxAge);
        Assert.Equal(limit, one.BirthToMonths);
        Assert.Equal(0, one.Price);
        Assert.True(one.ChildRequired);
    }

    [Fact]
    public void UsesTheEarlyYearsActivityCategoryAndRejectsConflictingInfantLimits()
    {
        var page = Page("Family", "Ages 0 to 6").Replace("class=\"session\"", "class=\"session cat-early_years\"");
        var reader = new DropInCalendar();
        var activity = Assert.Single(reader.Parse(Board, page));
        var result = Oggio.Application.Outings.SearchTopics.Include([activity], Oggio.Infrastructure.LocalData.Load());
        Assert.Contains("Play", Assert.Single(result).Interests);
        Assert.Empty(activity.Interests);
        Assert.Empty(reader.Parse(Board, page.Replace("Future Shapes", "Baby Circle")));
        Assert.Empty(reader.Parse(Board, page.Replace("Future Shapes", "Toddlers making music")));
        Assert.Empty(reader.Parse(Board, Page("All ages", "").Replace("Future Shapes", "Building ages 5 to 8")));
        Assert.Equal("Drop-in", Assert.Single(reader.Parse(Board, page.Replace("Future Shapes", "Registration"))).Category);
        Assert.Equal("Drop-in", Assert.Single(reader.Parse(Board, Page("Family", "Ages 0 to 6"))).Category);
    }

    [Fact]
    public void RequiresTrustedVenueSourceAndAudience()
    {
        var reader = new DropInCalendar();
        var html = Page("All ages", "");
        var item = Assert.Single(reader.Parse(Board, html));
        Assert.Null(item.Price);
        Assert.Empty(reader.Parse(Board, Page("Family", "Free")));
        Assert.Empty(reader.Parse(Board, Page("Kids", "Ages 10 to 6")));
        Assert.Empty(reader.Parse(Board, Page("Kids", "Ages 5 years")));
        Assert.Empty(reader.Parse(Board, Page("Family", "15 to 24 months")));
        Assert.Empty(reader.Parse(Board, html.Replace("Town Hall", "Unknown")));
        Assert.Empty(reader.Parse(Board, html.Replace("Future Shapes", "Sold out")));
        Assert.Empty(reader.Parse(Board, html.Replace("Visit", "<span>Sold</span><span>out</span>")));
        Assert.Throws<InvalidDataException>(() => reader.Read(Board, html.Replace("Last checked", "Unknown")));
        Assert.Throws<InvalidDataException>(() => reader.Read(Board, html.Replace("</html>", "")));
    }

    private static readonly Uri Policy = new("https://centre.example.org/recreation/");
    private static readonly Source Reviewed = Board with
    {
        BookingPath = new("https://activities.example.org/town/enrol/"),
        Programmes = [new("sports", "Kids", 8, 14, Policy, "After School", Free: true)]
    };

    private static string Enrol(string fields = "", string activity = "Paddle Games") =>
        Page("Kids", fields).Replace("Future Shapes", "Drop In After School " + activity)
            .Replace("class=\"session\"", "class=\"session cat-sports\"")
            .Replace("https://provider.example.org/", Reviewed.BookingPath +
                "drop-in-after-school-" + activity.Replace(' ', '-').ToLowerInvariant() + "/78652");

    [Theory]
    [InlineData("Paddle Games")]
    [InlineData("Dance")]
    [InlineData("Tennis")]
    public void AppliesProgrammesAcrossNewActivitiesButRequiresAPublisherLink(string activity)
    {
        var reader = new DropInCalendar();
        var html = Enrol(activity: activity);
        var item = Assert.Single(reader.Parse(Reviewed, html));
        Assert.True(item.ChildRequired);
        Assert.True(item.FitsAges([8, 14]));
        Assert.False(item.FitsAges([6, 10]));
        Assert.Equal(0, item.Price);
        Assert.StartsWith(Reviewed.BookingPath!.AbsoluteUri, item.Url);
        Assert.Empty(reader.Parse(Board, html));
        Assert.Empty(reader.Parse(Reviewed, html.Replace("/town/", "/other/")));
        Assert.Empty(reader.Parse(Reviewed, html.Replace(".org/", ".org.evil.example/")));
        Assert.Empty(reader.Parse(Reviewed, html.Replace("78652", "123?redirect=elsewhere")));
        Assert.Empty(reader.Parse(Reviewed, html.Replace("drop-in-", "mismatch-")));
        Assert.Empty(reader.Parse(Reviewed, html.Replace("cat-sports", "cat-library")));
        Assert.Empty(reader.Parse(Reviewed, html.Replace("Kids", "Family")));
        Assert.Empty(reader.Parse(Reviewed, html.Replace("After School", "After Schoolhouse")));
    }

    [Fact]
    public void ASharedPriceDoesNotMeanEverySessionIsOpenToTheWholeProgramme()
    {
        var split = Reviewed with { Programmes = [Reviewed.Programmes![0] with { RequireSessionAges = true }] };
        var reader = new DropInCalendar();
        Assert.Empty(reader.Parse(split, Enrol()));
        Assert.Empty(reader.Parse(split, Enrol("Free")));
        Assert.Empty(reader.Parse(split, Enrol("Ages 7 to 9")));
        Assert.Empty(reader.Parse(split, Enrol("Ages 14 to 16")));

        var younger = Assert.Single(reader.Parse(split, Enrol("Ages 8 to 11")));
        var older = Assert.Single(reader.Parse(split, Enrol("Ages 12 to 14 · Free")));
        Assert.Equal(0, younger.Price);
        Assert.Equal(0, older.Price);
        Assert.True(younger.FitsAges([8, 11]));
        Assert.True(older.FitsAges([12, 14]));
        Assert.False(younger.FitsAges([11, 12]));
        Assert.False(older.FitsAges([11, 12]));
        Assert.Null(Assert.Single(reader.Parse(split, Enrol("Ages 12 to 14")
            .Replace("78652", "bad"))).Price);
    }

    [Fact]
    public void DoesNotReplaceContradictoryValuesOrBroadenNarrowerSessions()
    {
        var reader = new DropInCalendar();
        var item = Assert.Single(reader.Parse(Reviewed, Enrol("Ages 9 to 10")));
        Assert.False(item.FitsAges([8]));
        Assert.True(item.FitsAges([9]));
        Assert.False(item.FitsAges([14]));
        Assert.Empty(reader.Parse(Reviewed, Enrol("Ages 6 to 9")));
        Assert.Empty(reader.Parse(Reviewed, Enrol("Starts at age 10")));
        Assert.Empty(reader.Parse(Reviewed, Enrol("$5")));
        Assert.Empty(reader.Parse(Reviewed, Enrol(activity: "Tennis 16")));
        Assert.Empty(reader.Parse(Reviewed, Enrol(activity: "Adults Only")));
        Assert.Empty(reader.Parse(Reviewed, Enrol(activity: "Advanced Baseball")));
        var fallback = Assert.Single(reader.Parse(Reviewed, Enrol("Ages 8 to 14").Replace("78652", "bad")));
        Assert.EndsWith("#d-2029-01-23", fallback.Url);
        Assert.Null(fallback.Price);
    }

    [Theory]
    [InlineData("Spanish", "Sing Along")]
    [InlineData("Arabic", "Book Club")]
    [InlineData("French", "Craft Circle")]
    public void PreservesPublishedLanguagesAndChecksTheEntireLinkBeforeUsingFamilyGuidance(string language, string topic)
    {
        var source = Reviewed with { Programmes = [new("library", "Family", 0, 120, Policy, "Family")] };
        var reader = new DropInCalendar();
        string Library(string subject, string suffix, string details = "")
        {
            var caption = $"Multilingual {subject}: {suffix}";
            var key = caption.Replace(":", "").Replace(' ', '-').ToLowerInvariant();
            return Page("Family", details).Replace("Future Shapes", caption)
                .Replace("class=\"session\"", "class=\"session cat-library\"")
                .Replace("https://provider.example.org/", source.BookingPath + key + "/39287");
        }
        var html = Library($"Family {topic}", language);
        var result = Assert.Single(reader.Parse(source, html));
        Assert.Equal($"Multilingual Family {topic}: {language}", result.Title);
        Assert.True(result.ChildRequired);
        Assert.Null(result.Price);
        Assert.True(result.FitsAges([2, 12]));
        Assert.EndsWith("/39287", result.Url);
        Assert.Equal(9, Assert.Single(reader.Parse(source, Library($"Family {topic}", language, "Ages 5 to 9"))).MaxAge);
        Assert.Empty(reader.Parse(source, html.Replace(language.ToLowerInvariant() + "/39287", "english/39287")));
        Assert.Empty(reader.Parse(source, html.Replace("cat-library", "cat-sports")));
        Assert.Empty(reader.Parse(source, Library($"Family {topic}", "Members")));
        Assert.Empty(reader.Parse(source, Library($"Family {topic}", "Age 12")));
        Assert.Empty(reader.Parse(source, Library($"Family {topic}", language + ": Morning")));
        Assert.Empty(reader.Parse(source, Library("Adult Family Club", language)));
        Assert.Empty(reader.Parse(source, Library("Youth Book Club", language)));
    }

    private static readonly Source Recreation = Reviewed with
    {
        Programmes =
        [
            new("classes", "All ages", 8, 120, Policy, "Open Studio", "Painting"),
            new("classes", "All ages", 3, 120, Policy, "Free Family", "Printmaking", true),
            new("classes", "Kids", 9, 13, Policy, "Youth", "Printmaking", true)
        ]
    };

    private static string OpenClass(string name, string slug, string fields = "") =>
        Page("All ages", fields).Replace("Future Shapes", name)
            .Replace("class=\"session\"", "class=\"session cat-classes\"")
            .Replace("https://provider.example.org/", Reviewed.BookingPath + slug + "/57871");

    [Fact]
    public void PublisherGuidanceNarrowsOpenAttendanceOnlyInTheReviewedCategory()
    {
        var reader = new DropInCalendar();
        var open = OpenClass("Open & Studio Painting", "open-studio-painting");
        var paint = Assert.Single(reader.Parse(Recreation, open));
        Assert.Equal((8, 120, "Ages 8 and up"), (paint.MinAge, paint.MaxAge, paint.Audience));
        Assert.False(paint.FitsAges([7, 8]));
        Assert.True(paint.FitsAges([8, 12]));
        Assert.False(paint.ChildRequired);
        Assert.Null(paint.Price);
        var prints = Assert.Single(reader.Parse(Recreation, OpenClass("Free Family Printmaking", "free-family-printmaking")));
        Assert.Equal(0, prints.Price);
        Assert.False(prints.FitsAges([2]));
        Assert.True(prints.FitsAges([3]));
        var mixed = OpenClass("Family Reading", "family-reading").Replace("cat-classes", "cat-library");
        Assert.Equal(0, Assert.Single(reader.Parse(Recreation, mixed)).MinAge);
        var kids = OpenClass("Youth Printmaking", "youth-printmaking").Replace("All ages", "Kids");
        Assert.Equal(13, Assert.Single(reader.Parse(Recreation, kids)).MaxAge);
    }

    [Fact]
    public void ABranchMinimumOnlyNarrowsTheMatchingProgrammeAtThatLocation()
    {
        static Registry Load(Source source) => Registry.Read(new MemoryStream(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Registry([source]))));
        var minimum = Recreation.Programmes![0] with { Venue = "Town Hall" };
        var board = Recreation with
        {
            Venues = new() { ["Town Hall"] = new(43, -79), ["East Hall"] = new(44, -79) },
            Programmes = [minimum]
        };
        var reader = new DropInCalendar();
        var first = OpenClass("Open Studio Painting", "open-studio-painting");
        var second = first.Replace("Town Hall", "East Hall");
        Assert.Single(Load(board).Sources);
        var visit = Assert.Single(reader.Parse(board, first));
        Assert.False(visit.FitsAges([7, 10]));
        Assert.True(visit.FitsAges([8, 10]));
        Assert.Null(visit.Price);
        Assert.Equal(0, Assert.Single(reader.Parse(board, second)).MinAge);
        Assert.Equal(0, Assert.Single(reader.Parse(board, OpenClass("Family Tales", "family-tales"))).MinAge);
        Assert.Empty(reader.Parse(board, first.Replace("57871", "broken")));
        Assert.Empty(reader.Parse(board, first.Replace("cat-classes", "cat-other")));
        Assert.Empty(reader.Parse(board, first.Replace("Painting", "Painting Advanced")));
        var both = board with { Programmes = [minimum, minimum with { Venue = "East Hall", MinAge = 11 }] };
        Assert.Single(Load(both).Sources);
        Assert.Equal(11, Assert.Single(reader.Parse(both, second)).MinAge);
        Assert.Throws<InvalidDataException>(() => Load(board with { Programmes = [minimum with { Free = true }] }));
        Assert.Throws<InvalidDataException>(() => Load(board with { Programmes = [minimum with { Venue = "Unknown" }] }));
        Assert.Throws<InvalidDataException>(() => Load(board with { Programmes = [minimum, minimum with { Venue = null }] }));
    }

    [Fact]
    public void MissingBookingOrConflictingLimitsDoNotFallBackToAllAges()
    {
        var reader = new DropInCalendar();
        var html = OpenClass("Open Studio Painting", "open-studio-painting");
        foreach (var page in new[]
        {
            html.Replace("57871", "oops"), html.Replace("open-studio-painting", "studio-painting"),
            html.Replace("cat-classes", "cat-classes cat-pool"), html.Replace("cat-classes", ""),
            html.Replace("cat-classes", "cat-library"), html.Replace("cat-classes", "cat-CLASSES"),
            html.Replace("class=\"s-go\"", "class=\"s-go\" hidden"),
            html.Replace("Painting", "Painting <span>members</span>"),
            html.Replace("Painting", "Painting <span class=tag>Kids</span>"),
            html.Replace("class=\"tag\"", "hidden class=\"tag\""),
            html.Replace("class=\"session", "hidden class=\"session"),
            OpenClass("Open Studio Drawing", "open-studio-drawing"),
            OpenClass("Open Studio Painting", "open-studio-painting", "Ages 5 to 10"),
            OpenClass("Open Studio Painting", "open-studio-painting", "Ages 5 to 10").Replace("All ages", "Family"),
            OpenClass("Free Family Printmaking", "free-family-printmaking", "$12")
        }) Assert.Empty(reader.Parse(Recreation, page));
    }

    [Theory]
    [InlineData("Kids Drop-In", true)]
    [InlineData("Kids drop in", true)]
    [InlineData("Kids Drop In Pottery", false)]
    [InlineData("Kids LEGO", false)]
    [InlineData("Kids Chess Club", false)]
    [InlineData("Kids After School", false)]
    public void OnlyAnUnnamedVisitMayUseTheReviewedSubject(string caption, bool applies)
    {
        var policy = new ProgrammePolicy("studio", "Kids", 6, 12, Policy, "Kids") { DropInTopic = "Dance" };
        var board = Reviewed with { Programmes = [policy] };
        var page = Page("Kids", "Ages 8 to 10")
            .Replace("Future Shapes", caption)
            .Replace("class=\"session\"", "class=\"session cat-studio\"")
            .Replace("https://provider.example.org/",
                board.BookingPath + caption.ToLowerInvariant().Replace(' ', '-') + "/30042");
        var reader = new DropInCalendar();
        var item = Assert.Single(reader.Parse(board, page));
        Assert.Equal(caption, item.Title);
        Assert.Null(item.Price);
        Assert.False(item.FitsAges([7]));
        var verified = Assert.Single(Domain.Verification.Check(null, [item], DateTimeOffset.UnixEpoch,
            new(["Dancing"], new(), new() { ["Dancing"] = ["Dance"] })));
        Assert.Equal(applies, verified.Interests.Contains("Dancing"));
        Assert.Empty(verified.Tags);
        Assert.Empty(Assert.Single(reader.Parse(board, page.Replace("/30042", "/wrong"))).Tags);
        Assert.Empty(Assert.Single(reader.Parse(board, page.Replace("cat-studio", "cat-studio cat-music"))).Tags);
        Assert.Empty(Assert.Single(reader.Parse(board, page.Replace("cat-studio", "cat-other"))).Tags);
        Assert.Empty(Assert.Single(reader.Parse(board, page.Replace("<span class=\"tag\"", "<em>Other</em><span class=\"tag\""))).Tags);
        Assert.Empty(Assert.Single(reader.Parse(board with { Programmes = [policy with { DropInTopic = null }] }, page)).Tags);
    }

    [Fact]
    public void ProgrammePoliciesNeedEvidenceAndAnApprovedPath()
    {
        static Registry Read(Source board) => Registry.Read(new MemoryStream(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new Registry([board]))));
        Assert.Single(Read(Reviewed).Sources);
        Assert.Single(Read(Recreation).Sources);
        var open = Recreation.Programmes![0];
        Assert.Throws<InvalidDataException>(() => Read(Recreation with { Programmes = [open with { Activity = null }] }));
        Assert.Throws<InvalidDataException>(() => Read(Recreation with { Programmes = [open with { Audience = "All Ages" }] }));
        Assert.Throws<InvalidDataException>(() => Read(Recreation with { Programmes = [open with { RequireSessionAges = true }] }));
        Assert.Throws<InvalidDataException>(() => Read(Recreation with { Programmes = [open, open with { Qualifier = "open studio" }] }));
        var rule = Reviewed.Programmes![0];
        var walkIn = rule with { Qualifier = rule.Audience, DropInTopic = "Dance" };
        Assert.Single(Read(Reviewed with { Programmes = [walkIn] }).Sources);
        Assert.Throws<InvalidDataException>(() => Read(Reviewed with { Programmes = [rule with { DropInTopic = "Dance" }] }));
        Assert.Throws<InvalidDataException>(() => Read(Reviewed with { Programmes = [walkIn with { DropInTopic = "Session 8" }] }));
        Assert.Throws<InvalidDataException>(() => Read(Reviewed with { Programmes = [walkIn with { Activity = "Cooking" }] }));
        Assert.True(Assert.Single(Read(Reviewed with { Programmes = [rule with { RequireSessionAges = true }] })
            .Sources).Programmes![0].RequireSessionAges);
        Assert.Throws<InvalidDataException>(() => Read(Reviewed with { Programmes = [rule, rule] }));
        Assert.Throws<InvalidDataException>(() => Read(Reviewed with { BookingPath = null }));
        Assert.Throws<InvalidDataException>(() => Read(Reviewed with { BookingPath = new("https://example.org/") }));
        Assert.Throws<InvalidDataException>(() => Read(Reviewed with { Programmes = [rule with { MaxAge = 7 }] }));
        Assert.Throws<InvalidDataException>(() => Read(Reviewed with { Programmes = [rule with { Evidence = new("http://example.org/") }] }));
    }

    [Fact]
    public async Task SourcesStayPrivateAndNewDatesWorkWithoutRefreshingForEveryFamily()
    {
        Assert.DoesNotContain(Registry.Load().Sources, s => s.Format == "local-drop-in");
        Assert.Contains(Registry.Load(true).Sources, s => s.Format == "local-drop-in");
        var start = DateTimeOffset.UtcNow.Date.AddYears(1);
        var clock = new Clock(new DateTimeOffset(start, TimeSpan.Zero).AddHours(16));
        var feed = new FakeFeed();
        var refresh = new RefreshHandler(feed, feed, [new DropInCalendar()], new(["Science"], []), clock);
        var format = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var month in Enumerable.Range(0, 13))
        {
            var date = start.AddMonths(month);
            clock.Advance(new DateTimeOffset(date, TimeSpan.Zero).AddHours(16) - clock.GetUtcNow());
            var html = Page("All ages", "<a class='venue'>Town Hall</a> · Free")
                .Replace("<h1>Town Hall", "<h1>All programmes")
                .Replace("2029-01-18", date.ToString("yyyy-MM-dd", format))
                .Replace("2029-01-23", date.AddDays(1).ToString("yyyy-MM-dd", format))
                .Replace("Future Shapes", $"New science topic {month}");
            feed.Response = new(html);
            await refresh.Handle(new(Board), default);
            var item = Assert.Single(feed.Latest!.Listings);
            Assert.Equal(date.AddDays(1), item.Start.UtcDateTime.Date);
            Assert.Equal($"New science topic {month}", item.Title);
            Assert.Equal(["Science"], item.Interests);
            Assert.Equal("Not due", await refresh.Handle(new(Board), default));
        }
        Assert.Equal(13, feed.Reads);
        clock.Advance(TimeSpan.FromHours(48));
        feed.Response = new(null);
        await Assert.ThrowsAsync<InvalidDataException>(() => refresh.Handle(new(Board), default));
    }
}
