using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Tests;

public class TorontoCalendarTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 10, 20, 0, 0, TimeSpan.Zero);
    private static readonly Source Recreation = new("Toronto", "toronto-drop-in",
        new("https://ckan0.cf.opendata.inter.prod-toronto.ca/api/3/action/datastore_search?resource_id=1"),
        "America/Toronto", true, "https://open.toronto.ca/open-data-licence/", []);
    private static readonly Source Library = Recreation with
    {
        Format = "toronto-library", Url = new("https://ckan0.cf.opendata.inter.prod-toronto.ca/api/3/action/datastore_search?resource_id=2")
    };
    private static readonly Registry Registry = new([Library, Recreation, Library with { Region = "Other" }]);
    private static readonly Listing Club = new("Book club", Now.AddHours(1), Now.AddHours(2), "Branch",
        43.61, -79.5, "https://tpl.bibliocommons.com/events/1", null, 6, 12, ["Books"], Now,
        Audience: "Ages 6–12", Category: "Reading", ChildRequired: true, Provider: "Toronto Public Library");
    private static readonly Listing Gym = Club with
    {
        Title = "Gym", Provider = "Toronto recreation", Url = "https://www.toronto.ca/facility",
        Category = "Sports", Price = 0
    };
    private sealed class PublicFeeds : IFeedStore
    {
        public FeedSnapshot? LibraryData { get; set; } = new(Library.Url.AbsoluteUri, Now.AddHours(-1), "private-tag", null,
            [Club, Club with { Start = Club.Start.AddDays(1), End = Club.End.AddDays(1) },
             Club with { Start = Now.AddDays(-1) }, Club with { Start = Now.AddDays(30) }]);

        public Task<FeedSnapshot?> Find(string url, CancellationToken token)
        {
            if (url == Library.Url.AbsoluteUri) return Task.FromResult(LibraryData);
            Assert.Equal(Recreation.Url.AbsoluteUri, url);
            return Task.FromResult<FeedSnapshot?>(new(url, Now, null, null, [Gym]));
        }
        public Task Put(FeedSnapshot snapshot, CancellationToken token) => throw new InvalidOperationException();
    }

    [Fact]
    public async Task PackagesOnlyTheUpcomingPublicCityFactsWithTheEarlierObservationTime()
    {
        var data = await TorontoCalendar.Create(Registry, new PublicFeeds(), Now, default);
        using var document = JsonDocument.Parse(data);
        var result = document.RootElement;
        Assert.Equal(1, result.GetProperty("version").GetInt32());
        Assert.Equal(Now.AddHours(-1), result.GetProperty("asOf").GetDateTimeOffset());
        Assert.Equal(3, result.GetProperty("count").GetInt32());
        var groups = result.GetProperty("events");
        Assert.Equal(2, groups.GetArrayLength());
        Assert.Equal(2, groups[0].GetProperty("times").GetArrayLength());
        Assert.Equal("2026-07-10T17:00:00-04:00", groups[0].GetProperty("times")[0][0].GetString());
        Assert.Equal(6, groups[0].GetProperty("details").GetProperty("minAge").GetInt32());
        foreach (var field in new[] { "private-tag", "ckan0", "latitude", "longitude", "verifiedAt", "interests", "mapping" })
            Assert.DoesNotContain(field, result.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RequiresBothApprovedCitySourcesAndDeclinesExpiredOrMisattributedFiles()
    {
        Assert.Throws<InvalidDataException>(() => TorontoCalendar.Sources(new([Library, Recreation with { Approved = false }])));
        var feeds = new PublicFeeds();
        var snapshot = feeds.LibraryData!;
        foreach (var bad in new FeedSnapshot?[]
        {
            null, snapshot with { CheckedAt = Now.AddDays(-2) }, snapshot with { GeneratedAt = Now.AddDays(-3) },
            snapshot with { Source = Recreation.Url.AbsoluteUri }, snapshot with { Listings = [Gym] },
            snapshot with { Listings = [Club with { Url = "https://elsewhere.example/" }] }
        })
        {
            feeds.LibraryData = bad;
            await Assert.ThrowsAsync<InvalidDataException>(() => TorontoCalendar.Create(Registry, feeds, Now, default));
        }
    }
}
