// Acceptance Test
// Traces to: L2-256, L2-258
// Description: Check a whole event file offline and report each problem by JSON path without repeating its value.
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Cli;
namespace Oggio.Tests;

public sealed class OgValidateTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("og-validate-").FullName;
    public void Dispose() => Directory.Delete(folder, true);

    private (int Exit, string Out, string Error) Validate(byte[] content, params string[] more)
    {
        var path = Path.Combine(folder, "events.json");
        File.WriteAllBytes(path, content);
        return Og(["events", "validate", "--input", path, .. more]);
    }

    private (int Exit, string Out, string Error) Validate(string text) => Validate(Encoding.UTF8.GetBytes(text));
    private (int Exit, string Out, string Error) Validate(JsonNode document) => Validate(document.ToJsonString());

    private static (int Exit, string Out, string Error) Og(string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var environment = new CliEnvironment(_ => throw new InvalidOperationException("Validation is offline."))
        {
            Clock = new Clock(EventFile.Now)
        };
        return (CliHost.Run(args, output, error, environment), output.ToString(), error.ToString());
    }

    private void Rejects(JsonNode document, string path, string code)
    {
        var result = Validate(document);
        Assert.Equal(2, result.Exit);
        Assert.Contains($"{path}  {code}", result.Error);
    }

    private void Accepts(JsonNode document)
    {
        var result = Validate(document);
        Assert.Equal((0, ""), (result.Exit, result.Error));
    }

    private static JsonObject One(Action<JsonObject> change)
    {
        var listing = EventFile.Listing();
        change(listing);
        return EventFile.Document(EventFile.Feed(listing));
    }

    private static JsonObject Header(Action<JsonObject> change)
    {
        var feed = EventFile.Feed(EventFile.Listing());
        change(feed);
        return EventFile.Document(feed);
    }

    private const string At = "$.feeds[0].Listings[0]";

    [Fact]
    public void L2_256_2_TheDocumentedExampleIsValid()
    {
        var design = File.ReadAllText(Repository("docs/detailed-designs/cli/validate-event-files/README.md"));
        var example = design.Split("```json")[1].Split("```")[0];
        var result = Validate(example);
        Assert.Equal((0, ""), (result.Exit, result.Error));
        Assert.Contains("1 event", result.Out);
    }

    private static string Repository(string file)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "global.json"))) folder = folder.Parent;
        return Path.Combine(folder.FullName, file);
    }

    [Fact]
    public void L2_256_1_AcceptsEmptyFilesLateHeadersByteOrderMarksAndRepeatedSources()
    {
        Accepts(EventFile.Document());
        var late = $$"""{"feeds":[{"Listings":[{{EventFile.Listing().ToJsonString()}}],"CheckedAt":"2026-12-14T15:00:00+00:00","Format":"ical","Source":"{{EventFile.Source}}","GeneratedAt":"2026-12-14T14:00:00Z"}],"schemaVersion":1}""";
        Assert.Equal(0, Validate(late).Exit);
        Assert.Equal(0, Validate([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(late)]).Exit);
        Accepts(EventFile.Document(EventFile.Feed(EventFile.Listing()), EventFile.Feed()));
    }

    [Fact]
    public void L2_256_1_AcceptsEveryFactAnExportCanContain()
    {
        var snapshot = new Oggio.Domain.FeedSnapshot(EventFile.Source, EventFile.Now.AddHours(-1), null, null,
        [
            new("Full", EventFile.Now.AddDays(1), EventFile.Now.AddDays(1).AddHours(1), "Hall", 1, 2,
                "https://example.org/e", null, 0, 17, ["science"], EventFile.Now.AddHours(-2), 2, true, "a.png",
                "Arts", "Families", true, "Library")
            {
                FirstSeen = EventFile.Now.AddDays(-1), BirthToMonths = 6, PublisherUpdatedAt = EventFile.Now,
                ProgrammeWindow = new(EventFile.Now, EventFile.Now.AddHours(2)), PublisherVenue = "Branch",
                VenueCalendarUrl = "https://example.org/v", OrganizerUrl = "https://example.org/o",
                Corroboration = new("https://example.org/c", "Heading"),
                StartConflict = new("https://example.org/s", EventFile.Now), HoursUncertain = true,
                RegisterBy = EventFile.Now, TicketQuote = new(5, 9, "fees"), DonationRequested = true,
                Facility = new("https://example.org/f", true, Oggio.Domain.Notice.Alert, EventFile.Now.AddDays(-1)),
                Supervision = new(new Uri("https://example.org/p"), [new(5, 2)]),
                DetailCheckedAt = EventFile.Now.AddHours(-2), AudienceUntil = EventFile.Now.AddDays(1)
            }
        ]);
        var listing = JsonSerializer.SerializeToNode(snapshot.Listings[0])!.AsObject();
        Accepts(Header(feed =>
        {
            feed["CheckedAt"] = JsonSerializer.SerializeToNode(snapshot.CheckedAt);
            feed["Listings"] = new JsonArray(listing);
        }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("{\"schemaVersion\":1,\"feeds\":[]} extra")]
    [InlineData("{\"schemaVersion\":1,\"feeds\":[],}")]
    [InlineData("// comment\n{}")]
    public void L2_258_2_RejectsMalformedJson(string text)
    {
        var result = Validate(text);
        Assert.Equal(2, result.Exit);
        Assert.Contains("syntax", result.Error);
    }

    [Fact]
    public void L2_258_2_RejectsDuplicateNamesAtEveryLevel()
    {
        var text = EventFile.Document(EventFile.Feed(EventFile.Listing())).ToJsonString();
        foreach (var (name, path) in new[] { ("schemaVersion", "$"), ("Source", "$.feeds[0]"), ("Title", At) })
        {
            var doubled = text.Replace($"\"{name}\":", $"\"{name}\":1,\"{name}\":");
            var result = Validate(doubled);
            Assert.Equal(2, result.Exit);
            Assert.Contains($"{path}  duplicate_property", result.Error);
        }
    }

    [Fact]
    public void L2_258_2_RejectsUnsupportedVersionsAndUnknownMembersWithoutEchoingTheirNames()
    {
        foreach (var version in new JsonNode?[] { 2, "1", 1.5, null })
        {
            var document = EventFile.Document();
            document["schemaVersion"] = version;
            Rejects(document, "$.schemaVersion", "unsupported_version");
        }
        var result = Validate(One(x => x["SECRET-NAME"] = "SECRET-VALUE"));
        Assert.Equal(2, result.Exit);
        Assert.Contains($"{At}  unknown_member", result.Error);
        Assert.DoesNotContain("SECRET", result.Error + result.Out);
        Rejects(Header(x => x["approved"] = true), "$.feeds[0]", "unknown_member");
        Rejects(One(x => x["TicketQuote"] = new JsonObject { ["Minimum"] = 1, ["x"] = 1 }), $"{At}.TicketQuote", "unknown_member");
    }

    [Fact]
    public void L2_258_2_RejectsMissingRequiredFactsAndWrongTypes()
    {
        foreach (var name in new[] { "Title", "Venue", "Start", "End", "Latitude", "Longitude", "Url", "Price", "MinAge", "MaxAge", "Interests" })
            Rejects(One(x => x.Remove(name)), $"{At}.{name}", "missing");
        foreach (var name in new[] { "Source", "Format", "CheckedAt", "Listings" })
            Rejects(Header(x => x.Remove(name)), $"$.feeds[0].{name}", "missing");
        Rejects(new JsonObject(), "$.feeds", "missing");
        Rejects(One(x => x["MinAge"] = "4"), $"{At}.MinAge", "type");
        Rejects(One(x => x["MinAge"] = 4.5), $"{At}.MinAge", "type");
        Rejects(One(x => x["Title"] = null), $"{At}.Title", "type");
        Rejects(One(x => x["Interests"] = new JsonArray((JsonNode?)null)), $"{At}.Interests", "type");
        Rejects(Header(x => x["Listings"] = new JsonObject()), "$.feeds[0].Listings", "type");
    }

    [Theory]
    [InlineData("http://example.org/a")]
    [InlineData("https://localhost/a")]
    [InlineData("https://192.168.0.1/a")]
    [InlineData("https://user:SECRET@example.org/a")]
    [InlineData("https://example.org:8443/a")]
    [InlineData("/relative")]
    [InlineData("file:///c:/x")]
    public void L2_258_2_RejectsSourceAndEventAddressesThatAreNotPublicHttps(string url)
    {
        Rejects(One(x => x["Url"] = url), $"{At}.Url", "link");
        Rejects(Header(x => x["Source"] = url), "$.feeds[0].Source", "link");
        foreach (var name in new[] { "VenueCalendarUrl", "OrganizerUrl" })
            Rejects(One(x => x[name] = url), $"{At}.{name}", "link");
        Assert.DoesNotContain("SECRET", Validate(One(x => x["Url"] = url)).Error);
    }

    [Fact]
    public void L2_258_2_RejectsInvalidOffsetsAndFutureObservations()
    {
        foreach (var time in new[] { "2026-12-19T10:00:00", "2026-12-19", "2026-12-19T10:00:00+25:00", "soon" })
            Rejects(One(x => x["Start"] = time), $"{At}.Start", "offset");
        Rejects(Header(x => x["CheckedAt"] = "2026-12-16T12:00:01Z"), "$.feeds[0].CheckedAt", "future");
        Rejects(Header(x => x["GeneratedAt"] = "2026-12-16T13:00:00Z"), "$.feeds[0].GeneratedAt", "future");
        Rejects(One(x => x["VerifiedAt"] = "2026-12-14T15:00:01Z"), $"{At}.VerifiedAt", "after_check");
        Rejects(One(x => x["DetailCheckedAt"] = "2026-12-14T15:00:01Z"), $"{At}.DetailCheckedAt", "after_check");
        // A stale observation is evidence too. Age is the catalogue's concern.
        Accepts(Header(x => x["CheckedAt"] = "2020-01-01T00:00:00Z"));
    }

    [Fact]
    public void L2_258_2_RejectsImpossibleFacts()
    {
        Rejects(One(x => x["Latitude"] = 90.1), $"{At}.Latitude", "coordinates");
        Rejects(One(x => x["Longitude"] = -181), $"{At}.Longitude", "coordinates");
        Rejects(One(x => x["Price"] = -0.01), $"{At}.Price", "price");
        Accepts(One(x => x["Price"] = null));
        Rejects(One(x => x["MaxAge"] = 3), $"{At}.MaxAge", "ages");
        Rejects(One(x => x["MaxAge"] = 121), $"{At}.MaxAge", "ages");
        Rejects(One(x => x["MinAge"] = -1), $"{At}.MinAge", "ages");
        Rejects(One(x => x["End"] = "2026-12-19T10:00:00-05:00"), $"{At}.End", "duration");
        Rejects(One(x => x["End"] = "2026-12-20T10:00:01-05:00"), $"{At}.End", "duration");
        Accepts(One(x => x["End"] = "2026-12-20T10:00:00-05:00"));
        // Elapsed time is measured in UTC, so offsets do not shorten an appointment.
        Rejects(One(x => x["End"] = "2026-12-19T11:00:00-04:00"), $"{At}.End", "duration");
    }

    [Fact]
    public void L2_258_2_AppliesTheStoredSnapshotRulesToNestedFacts()
    {
        Rejects(One(x => x["Title"] = "   "), $"{At}.Title", "text");
        Rejects(One(x => x["Title"] = new string('a', 241)), $"{At}.Title", "text");
        Rejects(One(x => x["Venue"] = ""), $"{At}.Venue", "text");
        Rejects(One(x => x["PublisherVenue"] = ""), $"{At}.PublisherVenue", "text");
        Rejects(One(x => x["RegisterBy"] = "2026-12-19T10:00:01-05:00"), $"{At}.RegisterBy", "register_after_start");
        Rejects(One(x => x["TicketQuote"] = new JsonObject { ["Minimum"] = 0 }), $"{At}.TicketQuote", "ticket");
        Rejects(One(x => x["TicketQuote"] = new JsonObject { ["Minimum"] = 2, ["Maximum"] = 1 }), $"{At}.TicketQuote", "ticket");
        Rejects(One(x => x["Corroboration"] = new JsonObject { ["Page"] = "http://example.org", ["PublisherTitle"] = "a" }), $"{At}.Corroboration", "evidence");
        Rejects(One(x => x["StartConflict"] = new JsonObject { ["Page"] = "nope", ["OtherStart"] = "2026-12-19T10:00:00Z" }), $"{At}.StartConflict.Page", "link");
        Rejects(One(x => x["Facility"] = new JsonObject { ["Page"] = "nope", ["ConfirmedIndoor"] = true, ["Status"] = "Alert" }), $"{At}.Facility.Page", "link");
        Rejects(One(x => x["Facility"] = new JsonObject { ["Page"] = "https://example.org/f", ["ConfirmedIndoor"] = true, ["Status"] = "Burning" }), $"{At}.Facility.Status", "type");
        Rejects(One(x => x["Supervision"] = new JsonObject { ["Evidence"] = "https://example.org/p", ["Bands"] = new JsonArray(new JsonObject { ["ThroughAge"] = 5, ["ChildrenPerCaregiver"] = 0 }) }), $"{At}.Supervision.Bands", "supervision");
        Rejects(One(x => x["ProgrammeWindow"] = new JsonObject { ["Start"] = "2026-12-19T11:00:00Z", ["End"] = "2026-12-19T10:00:00Z" }), $"{At}.ProgrammeWindow", "programme");
        Rejects(One(x => x["Sources"] = 0), $"{At}.Sources", "source_count");
    }

    [Fact]
    public void L2_258_1_ChecksTheWholeFileAndCountsEveryProblem()
    {
        var listings = Enumerable.Range(0, 150).Select(i => EventFile.Listing($"Walk {i}")).ToArray();
        listings[0]["Price"] = -1;
        listings[149]["Price"] = -1;
        var result = Validate(EventFile.Document(EventFile.Feed(listings)));
        Assert.Equal(2, result.Exit);
        Assert.Contains("$.feeds[0].Listings[149].Price  price", result.Error);
        Assert.Contains("150 events", result.Out);
        Assert.Contains("2 problems", result.Out);
    }

    [Fact]
    public void L2_258_1_ReadsLargeFilesInPieces()
    {
        var listings = Enumerable.Range(0, 2000).Select(i => EventFile.Listing($"Walk {i} {new string('x', 200)}")).ToArray();
        var result = Validate(EventFile.Document(EventFile.Feed(listings)));
        Assert.Equal(0, result.Exit);
        Assert.Contains("2000 events", result.Out);
    }

    [Fact]
    public void L2_258_1_JsonSummaryReportsCountsWithoutATarget()
    {
        var result = Validate(Encoding.UTF8.GetBytes(One(x => x["Price"] = -1).ToJsonString()), "--json");
        Assert.Equal(2, result.Exit);
        using var summary = JsonDocument.Parse(result.Out);
        Assert.Equal("validate", summary.RootElement.GetProperty("operation").GetString());
        Assert.Equal(JsonValueKind.Null, summary.RootElement.GetProperty("target").ValueKind);
        Assert.Equal("invalid", summary.RootElement.GetProperty("outcome").GetString());
        Assert.Equal(1, summary.RootElement.GetProperty("counts").GetProperty("read").GetInt64());
        Assert.Equal(1, summary.RootElement.GetProperty("counts").GetProperty("invalid").GetInt64());
        Assert.True(summary.RootElement.GetProperty("elapsedMs").GetInt64() >= 0);
    }

    [Fact]
    public void L2_258_1_AnUnreadableFileIsAFailureNotAnInvalidFile()
    {
        var result = Og(["events", "validate", "--input", Path.Combine(folder, "absent.json")]);
        Assert.Equal(4, result.Exit);
        Assert.DoesNotContain("absent.json", result.Out);
    }

    [Fact]
    public void L2_258_3_AddressesAreReadAsTextAndNeverFetched()
    {
        // A public address that does not exist is still a structurally valid fact.
        Accepts(One(x => x["Url"] = "https://no-such-host.example.org/<script>"));
    }
}
