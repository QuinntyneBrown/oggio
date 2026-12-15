// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the library notice reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public partial class DestinationCalendarTests
{
    private const string Name = "Read and sing with us";
    private static readonly Lazy<Listing> Announcement = new(() => Assert.Single(FamilyCard(Occasion("All ages welcome.", free: true,
        venue: "Public Library - North Hill Branch", title: Name + " at North Hill Library"))));
    private static Listing Notice => Announcement.Value;
    private static readonly DateTimeOffset Now = new(2036, 6, 6, 14, 30, 0, TimeSpan.Zero);
    private static readonly Listing Session = new(Name + ": The Silly Bear", Now.AddDays(1), Now.AddDays(1).AddMinutes(75), "North Hill Library",
        43.6201, -79.55, "https://books.example/event", null, 4, 8, ["Books"], null,
        Audience: "Children ages 4 to 8", ChildRequired: true, Provider: "Toronto Public Library");

    private static async Task<Listing[]> Calendar(Listing[] sessions, params Listing[] notices)
    {
        var library = Source with { Format = "toronto-library", Url = new("https://data.example/events") };
        using var index = new PublicCalendarIndex(new Clock(Now), new([Source, library]));
        FeedSnapshot[] feeds = [new(library.Url.AbsoluteUri, Now, null, null, sessions),
            new(Source.Url.AbsoluteUri, Now, null, null, notices)];
        return await index.Read(_ => Task.FromResult(feeds.ToDictionary(f => f.Source, f => (DateTimeOffset?)f.CheckedAt)),
            (_, _) => Task.FromResult(feeds), default);
    }

    [Fact]
    public async Task SecondaryAnnouncementAddsOnlyALinkToTheLibrarySession()
    {
        var old = Session with { PublisherUpdatedAt = Now.AddDays(-12) };
        var joined = Assert.Single(await Calendar([old], Notice with { VerifiedAt = Now }));
        Assert.Equal(new CalendarEvidence(Notice.Url, Notice.Title), joined.Corroboration);
        Assert.Equal(old, joined with { Corroboration = null });
        Assert.False(joined.FitsAges([10]));
        Assert.True(joined.NeedsAvailabilityCheck(Now));
        Assert.Empty(await Calendar([], Notice));
        Assert.Empty(await Calendar([Session with { HoursUncertain = true }], Notice));
        Assert.Empty(await Calendar([Session with { RegisterBy = Now }], Notice));
        Assert.Empty(FamilyCard(Occasion("All ages welcome.", venue: Session.Venue, title: Session.Title)));
    }

    [Fact]
    public async Task ConflictsOrMultipleMatchesLeaveOnlyTheOriginalLibraryInformation()
    {
        foreach (var other in new[]
        {
            Notice with { Venue = "Public Library - South Hill Branch" },
            Notice with { Title = "Story hour at North Hill Library" },
            Notice with { Title = Name + " at South Hill Library" },
            Notice with { Latitude = Notice.Latitude + 0.001 },
            Notice with { End = Notice.End.AddMinutes(1) },
            Notice with { Start = Notice.Start.AddMinutes(1) },
            Notice with { UnknownEnd = true },
            Notice with { Url = Session.Url }
        })
            Assert.Equal(Session, Assert.Single(await Calendar([Session], other)));
        Assert.Equal(Session, Assert.Single(await Calendar([Session], Notice, Notice with { Title = Name })));
        var two = await Calendar([Session, Session with { Title = Name + ": Another Story" }], Notice);
        Assert.Equal(2, two.Length);
        Assert.All(two, session => Assert.Null(session.Corroboration));
        var generic = Session with { Title = "Stories: Families" };
        Assert.Equal(generic, Assert.Single(await Calendar([generic], Notice with { Title = "Stories" })));
    }
}
