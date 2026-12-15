// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the library calendar reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class LibraryCalendarTests
{
    private const string Session = """
        BEGIN:VEVENT
        UID:12345
        DTSTART:20261216T233000Z
        DTEND:20261217T003000Z
        STATUS:CONFIRMED
        SUMMARY:Kids Discovery Club
        DESCRIPTION:Transient text.
        LOCATION:Central - Room 4
        GEO:43.68748;-79.75785
        DTSTAMP:20261214T131415Z
        END:VEVENT
        """;

    private static Source Library(string city)
    {
        var source = Registry.Load().Sources.Single(s => s.Format == "library-ical" && s.Region == city);
        return source with { Venues = new() { ["Central"] = new(43.68748, -79.75785, "Central Library") } };
    }

    private static string File(string session, string provider = "Brampton Library") =>
        $"BEGIN:VCALENDAR\nVERSION:2.0\nPRODID:-//{provider}//Event Calendar//EN\nMETHOD:PUBLISH\n{session}\nEND:VCALENDAR";

    [Fact]
    public void AssignsOnlyConfiguredDescriptionTopicsToLibraryProgrammes()
    {
        var catalog = Infrastructure.LocalData.Load();
        var reader = new LibraryCalendarAdapter(catalog);
        Domain.Listing Event(string description)
        {
            var sessions = reader.Parse(Library("Brampton"), File(Session.Replace("Transient text.", description)));
            return Assert.Single(Domain.Verification.Check(null, sessions, DateTimeOffset.UnixEpoch, catalog));
        }
        var item = Event("New hands-on STEM projects with friends.");
        Assert.Contains("Science", item.Interests);
        Assert.DoesNotContain("projects", item.ToString());
        Assert.DoesNotContain("Science", Event("Read a science fiction book about a steam train.").Interests);
        Assert.DoesNotContain("Science", Event("Unrelated activities.").Interests);
    }

    [Fact]
    public void ValidatesPublisherTimestampsBranchAndLinkWithoutStoringDescription()
    {
        var source = Library("Brampton");
        var data = new LibraryCalendarAdapter().Read(source, File(Session));
        var item = Assert.Single(data.Listings);
        Assert.Equal(new DateTimeOffset(2026, 12, 14, 13, 14, 15, TimeSpan.Zero), data.GeneratedAt);
        Assert.Equal("https://bramlib.libnet.info/event/12345", item.Url);
        Assert.Equal("Central Library", item.Venue);
        Assert.Equal("Central", item.PublisherVenue);
        Assert.DoesNotContain("Room 4", item.ToString());
        var stored = System.Text.Json.JsonSerializer.Serialize(item);
        Assert.Equal("Central", System.Text.Json.JsonSerializer.Deserialize<Domain.Listing>(stored)!.PublisherVenue);
        Assert.Equal("Brampton Library", item.Provider);
        Assert.True(item.FitsAges([6, 12]));
        Assert.False(item.FitsAges([4, 8]));
        Assert.False(item.FitsAges([]));
        Assert.Null(item.Price);
        Assert.Equal(23, item.Start.UtcDateTime.Hour);
        Assert.Equal(TimeSpan.FromHours(1), item.End - item.Start);
        Assert.DoesNotContain("Transient", item.ToString());
    }

    [Theory]
    [InlineData("12345", "../admin")]
    [InlineData("Central - Room 4", "Unknown - Room 4")]
    [InlineData("Central - Room 4", "Digital Library (Virtual Only) - ")]
    [InlineData("43.68748", "43.1")]
    [InlineData("CONFIRMED", "TENTATIVE")]
    [InlineData("CONFIRMED", "CONFIRMED\nCLASS:PRIVATE")]
    [InlineData("CONFIRMED", "CONFIRMED\nRRULE:FREQ=DAILY")]
    [InlineData("Transient text.", "Registration closed")]
    [InlineData("Transient text.", "This event is full")]
    [InlineData("Transient text.", "Registration is now closed")]
    [InlineData("Transient text.", "Join the wait list")]
    [InlineData("Kids Discovery Club", "Cancelled: Kids Discovery Club")]
    [InlineData("Kids Discovery Club", "Unclassified evening")]
    [InlineData("233000Z", "233000")]
    public void SkipsUnusableSessions(string from, string to)
    {
        var adapter = new LibraryCalendarAdapter();
        var items = adapter.Parse(Library("Brampton"), File(Session.Replace(from, to)));
        Assert.Empty(items);
    }

    [Theory]
    [InlineData("Brampton Library", "Hamilton Public Library")]
    [InlineData("END:VCALENDAR", "")]
    [InlineData("DTSTAMP:", "CUSTOM:")]
    [InlineData("20261214T131415Z", "20261232T131415Z")]
    [InlineData("METHOD:PUBLISH", "METHOD:REQUEST")]
    public void RejectsIncompleteOrUnrelatedSubscriptions(string from, string to)
    {
        var source = Library("Brampton");
        var adapter = new LibraryCalendarAdapter();
        Assert.Throws<InvalidDataException>(() => adapter.Read(source, File(Session).Replace(from, to)));
        Assert.Null(PublicLibrary.For(source with { Region = "Oakville" }));
    }

    [Theory]
    [InlineData("Oakville", "Sewing Workshop: Pencil case", "Ages 16+.")]
    [InlineData("Waterloo", "Chess Club", "Everyone Welcome")]
    [InlineData("Cambridge", "Mahjong Morning", "")]
    [InlineData("Ajax", "Makerspace Coding Club", "")]
    [InlineData("Middlesex", "Play & Learn", "Check dates and times")]
    public void SkipsUnconfirmedAudiencesAndSeriesWithUnreportedWaitlists(string city, string title, string description)
    {
        var source = Library(city);
        var text = Session.Replace("Kids Discovery Club", title).Replace("Transient text.", description);
        var content = File(text, PublicLibrary.For(source)!.Provider);
        Assert.Empty(new LibraryCalendarAdapter().Parse(source, content));
    }

    [Theory]
    [InlineData("Brampton", "Baby Storytime", "", 0, 1, false)]
    [InlineData("Brampton", "Movers and Shakers", "", 1, 3, false)]
    [InlineData("Brampton", "LEGO® Mania", "", 6, 12, false)]
    [InlineData("Brampton", "Technology Basics: Spreadsheets", "", 18, 120, true)]
    [InlineData("Waterloo", "Crafts", "For kids ages 6 to 10 years old.", 6, 10, false)]
    [InlineData("Waterloo", "Chess", "Everyone Welcome", 0, 120, true)]
    [InlineData("Oakville", "STEAM Play", "Ages 5-8", 5, 8, false)]
    [InlineData("Oakville", "Meditation Mondays", "Ages 16+.", 16, 120, true)]
    [InlineData("Cambridge", "Tween Crochet and Knit Drop-in", "", 10, 13, false)]
    [InlineData("Cambridge", "Ukulele Meet-Up", "", 18, 120, true)]
    [InlineData("Ajax", "Family Storytime + Ajax Reading Circle", "", 3, 12, false)]
    [InlineData("Ajax", "Art Hive", "", 0, 120, true)]
    [InlineData("Middlesex", "Glencoe Storytime", "All are welcome!", 0, 120, true)]
    [InlineData("Middlesex", "Play & Learn", "Free drop-in program for families with children 0-6 years old.", 0, 6, false)]
    [InlineData("Oakville", "Family Storytime", "Ages 6M-5Y", 0, 5, false)]
    [InlineData("Hamilton", "LEGO Build and Play", "", 6, 12, false)]
    [InlineData("Hamilton", "Family Storytime: Get Ready to Read", "", 0, 5, false)]
    public void UsesOnlyTheCorrectLibraryProgrammeRules(string city, string title, string description, int min, int max, bool adults)
    {
        var source = Library(city);
        var provider = PublicLibrary.For(source)!.Provider;
        var text = Session.Replace("Kids Discovery Club", title).Replace("Transient text.", description);
        var item = Assert.Single(new LibraryCalendarAdapter().Parse(source, File(text, provider)));
        Assert.Equal((min, max, adults), (item.MinAge, item.MaxAge, !item.ChildRequired));
        Assert.Equal(provider, item.Provider);
        Assert.Equal(source.Url.Host, new Uri(item.Url).Host);
    }
}
