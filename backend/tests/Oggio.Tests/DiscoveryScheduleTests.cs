// Acceptance Test
// Traces to: L2-058, L2-059
// Description: Verify refresh windows, when a source counts as stale, the Azure schedule and that a stored snapshot holds only source facts, using fixed values and no network.
using System.Text.Json;
using Oggio.Domain;
namespace Oggio.Tests;

public class DiscoveryScheduleTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 11, 12, 0, 0, TimeSpan.Zero);

    private static Listing At(DateTimeOffset start) => new("Swim", start, start.AddHours(1), "Pool", 43, -79,
        "https://example.org/swim", 0, 0, 12, ["Swimming"], null);

    private static FeedSnapshot Snapshot(DateTimeOffset checkedAt, params Listing[] listings) =>
        new("https://example.org/feed.ics", checkedAt, "\"tag\"", checkedAt, listings);

    [Theory]
    [InlineData(119, false)]
    [InlineData(120, true)]
    public void AnEmptySnapshotIsDueAfterTwoHours(int minutes, bool due) =>
        Assert.Equal(due, Verification.Due(Snapshot(Now.AddMinutes(-minutes)), Now));

    [Theory]
    [InlineData(119, false)]
    [InlineData(120, true)]
    public void ASnapshotWithAListingInTheNext48HoursIsDueAfterTwoHours(int minutes, bool due) =>
        Assert.Equal(due, Verification.Due(Snapshot(Now.AddMinutes(-minutes), At(Now.AddHours(47))), Now));

    [Theory]
    [InlineData(23 * 60 + 59, false)]
    [InlineData(24 * 60, true)]
    public void ASnapshotWithOnlyDistantListingsIsDueAfterTwentyFourHours(int minutes, bool due) =>
        Assert.Equal(due, Verification.Due(Snapshot(Now.AddMinutes(-minutes), At(Now.AddDays(5))), Now));

    [Fact]
    public void ASnapshotNeverCheckedIsDue() => Assert.True(Verification.Due(null, Now));

    [Fact]
    public void TheEarlierOfCheckAndPublisherTimeDecidesStalenessAtFortyEightHours()
    {
        var checkedAt = Now.AddHours(-1);
        var sent = Now.AddHours(-48);
        var snapshot = Snapshot(checkedAt) with { GeneratedAt = sent };
        Assert.Equal(sent, snapshot.AsOf());
        Assert.False(Verification.Fresh(snapshot.AsOf(), Now));
        Assert.True(Verification.Fresh(snapshot.AsOf(), Now.AddMinutes(-1)));
        Assert.Equal(checkedAt, (Snapshot(checkedAt) with { GeneratedAt = Now.AddHours(1) }).AsOf());
    }

    [Fact]
    public void TheJobRunsAtTenTwelveSixteenAndTwentyOneUtcWithA480SecondTimeout()
    {
        var bicep = File.ReadAllText(Path.Combine(Repo(), "infra/platform.bicep"));
        Assert.Contains("var discoveryCron = '0 10,12,16,21 * * *'", bicep);
        Assert.Contains("name: 'Jobs__Schedule', value: discoveryCron", bicep);
        var at = bicep.IndexOf("cronExpression: discoveryCron", StringComparison.Ordinal);
        Assert.True(at > 0);
        var job = bicep[Math.Max(0, at - 400)..at];
        Assert.Contains("replicaTimeout: 480", job);
    }

    [Fact]
    public void AStoredSnapshotHoldsOnlySourceFactsAndNoDescriptionOrRawPayload()
    {
        var json = JsonSerializer.Serialize(Snapshot(Now, At(Now.AddHours(3))) with { Mapping = "digest" });
        using var doc = JsonDocument.Parse(json);
        var allowed = new[] { "Source", "CheckedAt", "Tag", "Modified", "Listings", "GeneratedAt", "Mapping", "Details" };
        Assert.All(doc.RootElement.EnumerateObject().Select(p => p.Name), name => Assert.Contains(name, allowed));
        var listing = doc.RootElement.GetProperty("Listings")[0];
        foreach (var banned in new[] { "Description", "Body", "Raw", "Payload", "Content" })
            Assert.False(listing.TryGetProperty(banned, out _), banned);
        Assert.DoesNotContain("<html", json, StringComparison.OrdinalIgnoreCase);
    }

    private static string Repo()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Dockerfile"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
