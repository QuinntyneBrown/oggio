// Acceptance Test
// Traces to: L2-056, L2-057
// Description: Verify the calendar overview reader keeps only explicit, corroborated facts and rejects ambiguous, conflicting or restricted evidence.
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class CalendarOverviewTests
{
    private static readonly Source Calendar = CalendarIndexTests.Calendar with
    {
        Format = "local-venue",
        Series = new(["lessons", "theatre"], new() { ["Hall"] = new("https://hall.example/family") })
    };
    private static readonly DateTimeOffset Start = new(2033, 5, 1, 14, 0, 0, TimeSpan.Zero);

    private class Adapter : ISeriesCalendar
    {
        public string Format => Calendar.Format;
        public string[] Links = [];
        public IEnumerable<Listing> Parse(Source source, string content) => throw new NotSupportedException();
        private static Listing Show(string name, Uri url) => new(name, Start, Start.AddHours(1), "Hall",
            43.6, -79.6, url.AbsoluteUri, null, 0, 99, [], null);
        public CalendarOverview Index(Source source, string content, DateOnly first) =>
            new([Show("One-off", new(source.Url, "/events/solo")), Show("Broad", new(source.Url, "/events/series"))],
                Links.Select(path => new CalendarLink(new Uri(source.Url, path), first, true)).ToArray());
        public IEnumerable<Listing> Sessions(Source detail, CalendarLink link, string content) =>
            [Show(content, detail.Url), Show("Off-site", new("https://other.example/events/one"))];
    }

    private readonly CalendarIndexTests.Pages pages = new();
    private readonly FakeFeed store = new();
    private readonly Clock clock = new(Start.AddHours(-12));
    private readonly Adapter adapter = new();
    private Task<string> Read()
    {
        pages.Bodies["/whats-on/"] = "Overview";
        var handler = new RefreshHandler(store, pages, [adapter], Infrastructure.LocalData.Load(),
            clock, new CalendarIndex());
        return handler.Handle(new(Calendar), default);
    }

    [Fact]
    public async Task OneIndexPreservesIndependentEventsAndRefreshesDetailsSeparately()
    {
        await Read();
        Assert.Single(pages.Visits);
        Assert.Equal(2, Verification.Merge([store.Latest!], clock.GetUtcNow()).Length);
        adapter.Links = ["/events/series"];
        clock.Advance(TimeSpan.FromHours(2));
        await Read();
        Assert.Equal(1, store.Latest!.Details!.Failed);
        var only = Assert.Single(Verification.Merge([store.Latest], clock.GetUtcNow()));
        Assert.Equal("One-off", only.Title);
        Assert.NotNull(only.VerifiedAt);
        pages.Bodies["/events/series"] = "Matinee";
        clock.Advance(TimeSpan.FromHours(2));
        await Read();
        var merged = Verification.Merge([store.Latest!], clock.GetUtcNow());
        Assert.Equal(2, merged.Length);
        Assert.Null(Assert.Single(merged, x => x.Title == "Matinee").VerifiedAt);
        Assert.Equal(5, pages.Visits.Count);
    }

    [Theory]
    [InlineData("https://other.example/events/show")]
    [InlineData("http://calendar.example/events/show")]
    [InlineData("/events/another/path")]
    [InlineData("/events/show?redirect=next")]
    [InlineData("/events/show#one")]
    [InlineData("/other/show")]
    public async Task RejectsUnexpectedSeriesTargetsBeforeFetching(string path)
    {
        adapter.Links = ["/events/show", path];
        await Assert.ThrowsAsync<InvalidDataException>(Read);
        Assert.Single(pages.Visits);
        Assert.Null(store.Latest);
    }

    [Fact]
    public void RequiresBoundedLocalSeriesAndKnownAdmissionPolicies()
    {
        static Registry Load(Source source)
        {
            using var data = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new Registry([source])));
            return Registry.Read(data);
        }
        var good = Calendar.Series!;
        Assert.Equal(good.Priority, Load(Calendar).Sources.Single().Series!.Priority);
        Assert.Throws<InvalidDataException>(() => Load(Calendar with { Format = "local-schema" }));
        Assert.Throws<InvalidDataException>(() => Load(Calendar with { DetailPath = null }));
        Assert.Throws<InvalidDataException>(() => Load(Calendar with { Series = good with { Priority = ["one", "one"] } }));
        Assert.Throws<InvalidDataException>(() => Load(Calendar with { Series = good with { Priority = ["a/b"] } }));
        Assert.Throws<InvalidDataException>(() => Load(Calendar with { Series = good with
            { FamilyAdmission = new() { ["Other"] = new("https://other.example") } } }));
        Assert.Throws<InvalidDataException>(() => Load(Calendar with { Series = good with
            { FamilyAdmission = new() { ["Hall"] = new("http://hall.example") } } }));
    }
}
