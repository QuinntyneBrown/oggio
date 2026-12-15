// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the family sessions reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public partial class DestinationCalendarTests
{
    private const string Pair = "Families are invited to story time. Two seatings each day from 10:30 to 11:45 a.m. and 1:00 to 2:15 p.m.";
    private static object Occasion(string details = Pair, string end = "2036-06-07T15:45:00Z",
        bool free = false, string category = "event-kids-family", string title = "Read together", string venue = "Garden") => new
    {
        title, venue, slug = "read", categories = new[] { category }, description = details,
        startDate = "2036-06-07T14:30:00Z", endDate = end, coordinates = new { lat = 43.62, lng = -79.55 },
        otherFeatures = free ? new[] { "free" } : []
    };

    private static Oggio.Domain.Listing[] FamilyCard(object item) =>
        new LocalVenueAdapter(LocalData.Load()).Index(Source, Board(item), new(2036, 6, 1)).Direct;

    [Fact]
    public void KeepsActivityLabelsButDiscardsNewsTextAndOtherPublisherTags()
    {
        var invitation = Occasion(Pair.Replace("story time", "a gallery tour with free play"));
        var items = FamilyCard(invitation);
        var saved = Oggio.Domain.Verification.Check(null, items, new(2036, 6, 5, 0, 0, 0, TimeSpan.Zero), LocalData.Load());
        Assert.Equal(2, saved.Length);
        Assert.All(saved, entry =>
        {
            var found = ActivitySearch.AfterStorage(entry);
            Assert.Contains("Museums", found.Interests);
            Assert.Contains("Play", found.Interests);
            Assert.DoesNotContain("event-kids-family", found.Category);
            Assert.DoesNotContain("gallery tour", found.Category);
        });
    }

    [Fact]
    public void MatchingTimePairSuppliesExactlyTwoSessionsOnTheLocalDate()
    {
        var items = FamilyCard(Occasion());
        Assert.Equal(2, items.Length);
        Assert.All(items, item =>
        {
            Assert.Equal(TimeSpan.FromMinutes(75), item.End - item.Start);
            Assert.Equal(0, item.MinAge);
            Assert.Null(item.Price);
            Assert.Contains("Books", item.Tags);
        });
        Assert.Equal(new DateTimeOffset(2036, 6, 7, 17, 0, 0, TimeSpan.Zero), items[1].Start);
        var alternate = Pair.Replace("seatings each day from ", "sessions: ");
        Assert.All(FamilyCard(Occasion(alternate, free: true)), item => Assert.Equal(0m, item.Price));
        var conflict = FamilyCard(Occasion(Pair.Replace("story time", "story time with paid admission"), free: true));
        Assert.Equal(2, conflict.Length);
        Assert.All(conflict, item => Assert.Null(item.Price));
    }

    [Theory]
    [InlineData("10:30", "10:45")]
    [InlineData("11:45", "11:30")]
    [InlineData("1:00 to 2:15 p.m.", "11:00 to 11:45 a.m.")]
    [InlineData("1:00 to 2:15 p.m.", "1:00 to 2:15")]
    [InlineData("1:00 to 2:15 p.m.", "8:45 to 9:15 a.m.")]
    [InlineData("2:15 p.m.", "2:15 p.m. except Saturdays")]
    [InlineData("2:15 p.m.", "2:15 p.m. and 4 to 5 pm")]
    [InlineData("Two seatings", "Three seatings")]
    [InlineData("Two seatings", "Doors open earlier. Two seatings")]
    [InlineData("Families are invited", "Adults are invited")]
    [InlineData("Families are invited", "Families are invited. Ages 10+")]
    [InlineData("Families are invited", "All ages except toddlers")]
    [InlineData("Families are invited", "Family friendly show for ages six through ten")]
    [InlineData("Families are invited", "Families are invited. Doors open at noon")]
    [InlineData("Families are invited", "Families are invited. Members only")]
    [InlineData("Families are invited", "Not family-friendly")]
    [InlineData("Families are invited", "Families are invited to a cancelled event")]
    [InlineData("Families are invited", "Families are invited. Doors at 10 am")]
    public void DoesNotInferConflictingTimesEligibilityOrExtraDates(string before, string after)
    {
        var description = Pair.Replace(before, after);
        Assert.NotEqual(Pair, description);
        Assert.Empty(FamilyCard(Occasion(description)));
    }

    [Fact]
    public void ADirectInvitationNeedsFamilyCategoryAndADefinedNonPlaceholderDuration()
    {
        const string info = "A puppet performance for the whole family.";
        var item = Assert.Single(FamilyCard(Occasion(info, free: true)));
        Assert.Equal(0m, item.Price);
        Assert.Empty(FamilyCard(Occasion(info, category: "food-drink")));
        Assert.Empty(FamilyCard(Occasion(info, end: "2036-06-07T15:30:00Z")));
        Assert.Empty(FamilyCard(Occasion(info, end: "2036-06-07T14:30:00Z")));
        Assert.Empty(FamilyCard(Occasion(info, end: "2036-06-08T15:30:00Z")));
    }

    [Fact]
    public void AStadiumTourMustNameAnApprovedSportsVenueOnATourListing()
    {
        var adapter = new LocalVenueAdapter();
        var calendar = Source with { Venues = new() { ["Estuary Stadium"] = new(43.62, -79.55), ["Gallery"] = new(43.62, -79.55) } };
        Oggio.Domain.Listing[] Try(string title, string venue = "Estuary Stadium", string category = "tours") =>
            adapter.Index(calendar, Board(Occasion("Meet in the lobby.", category: category, venue: venue, title: title)),
                new(2036, 6, 1)).Direct;
        var item = Assert.Single(Try("Estuary Stadium guided tour"));
        Assert.Equal("Sports tour", item.Category);
        Assert.Equal(18, item.MinAge);
        Assert.Empty(Try("Guided tour at Gallery", "Gallery"));
        Assert.Empty(Try("Side Arena guided tour", "Side Arena"));
        Assert.Empty(Try("Side Arena guided tour"));
        Assert.Empty(Try("Estuary Stadium game"));
        Assert.Empty(Try("Estuary Stadium guided tour", category: "live-sports"));
    }
}
