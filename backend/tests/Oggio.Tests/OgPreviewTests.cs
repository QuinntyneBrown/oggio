// Acceptance Test
// Traces to: L2-259, L2-260, L2-261
// Description: Preview an import by comparing occurrences within each approved source, without writing anything.
using System.Text.Json;
using System.Text.Json.Nodes;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Transfer;
namespace Oggio.Tests;

public sealed class OgPreviewTests : IDisposable
{
    private readonly TransferSite site = new();
    public void Dispose() => site.Dispose();
    private static DateTimeOffset Now => TransferSite.Now;
    private static readonly DateTimeOffset Ten = Now.AddHours(-2), Eleven = Now.AddHours(-1);
    private const string One = "https://one.example.org/calendar";
    private const string Two = "https://two.example.org/calendar";

    internal static JsonObject Feed(DateTimeOffset checkedAt, string source, params Oggio.Domain.Listing[] listings) => new()
    {
        ["Source"] = source,
        ["Format"] = "ical",
        ["CheckedAt"] = checkedAt.ToString("O"),
        ["Listings"] = new JsonArray(listings.Select(x => JsonSerializer.SerializeToNode(x)).ToArray())
    };

    private static Oggio.Domain.Listing Walk(decimal price = 0, string title = "Winter walks") =>
        TransferSite.Listing(title, price: price);

    private Task Destination(params object[] more) => site.Seed(
    [
        TransferSite.Approved(One),
        TransferSite.Row(One, new(One, Ten, null, null, [Walk()])),
        .. more
    ]);

    private (int Exit, JsonElement Counts, string Error) Preview(JsonObject document, string target = "--local")
    {
        var path = site.Write($"{Guid.NewGuid():N}.json", document);
        var result = site.Og("events", "import", target, "--input", path, "--dry-run", "--json");
        var summary = JsonDocument.Parse(result.Out).RootElement;
        return (result.Exit, summary.GetProperty("counts"), result.Error);
    }

    private static (long Added, long Updated, long Unchanged, long Older, long Conflicts, long Rejected) Totals(JsonElement c) =>
        (c.GetProperty("proposed").GetProperty("added").GetInt64(), c.GetProperty("proposed").GetProperty("updated").GetInt64(),
         c.GetProperty("unchanged").GetInt64(), c.GetProperty("older").GetInt64(),
         c.GetProperty("conflicts").GetInt64(), c.GetProperty("rejected").GetInt64());

    private static (long, long) Committed(JsonElement c) =>
        (c.GetProperty("committed").GetProperty("added").GetInt64(), c.GetProperty("committed").GetProperty("updated").GetInt64());

    [Fact]
    public async Task L2_260_2_TheWorkedComparisonReportsProposedAndZeroCommittedCounts()
    {
        await Destination();
        var before = File.ReadAllBytes(site.Database);
        var result = Preview(EventFile.Document(
            Feed(Eleven, One, Walk(5), Walk(5)),
            Feed(Ten.AddHours(-1), One, Walk(3)),
            Feed(Eleven, "https://unknown.example.org/calendar", Walk())));
        Assert.Equal(5, result.Exit);
        Assert.Equal(4, result.Counts.GetProperty("read").GetInt64());
        Assert.Equal((0, 1, 1, 1, 0, 1), Totals(result.Counts));
        Assert.Equal((0, 0), Committed(result.Counts));
        Assert.Contains("$.feeds[2].Listings[0]  unknown_source", result.Error);
        Assert.Equal(before, File.ReadAllBytes(site.Database));
    }

    [Fact]
    public async Task L2_259_2_EquallyRecentDifferentFactsBlockTheWholeImport()
    {
        await Destination();
        var result = Preview(EventFile.Document(Feed(Eleven, One, Walk(5), Walk(6), Walk(title: "Swim"))));
        Assert.Equal(2, result.Exit);
        Assert.Equal((1, 0, 0, 0, 2, 0), Totals(result.Counts));
        Assert.Contains("$.feeds[0].Listings[1]  conflict", result.Error);
        Assert.Contains(Oggio.Domain.Verification.EventId(Walk()), result.Error);
        Assert.DoesNotContain("Winter walks", result.Error);

        // A tie with the stored copy also conflicts, and names the stored side.
        var stored = Preview(EventFile.Document(Feed(Ten, One, Walk(9))));
        Assert.Equal(2, stored.Exit);
        Assert.Contains("stored", stored.Error);

        // A tie among older copies cannot block a newer winner.
        var older = Preview(EventFile.Document(Feed(Eleven, One, Walk(5)), Feed(Ten.AddHours(-1), One, Walk(1), Walk(2))));
        Assert.Equal(0, older.Exit);
        Assert.Equal((0, 1, 0, 2, 0, 0), Totals(older.Counts));
    }

    [Fact]
    public async Task L2_259_1_CaseWhitespaceAndOffsetsAreOneOccurrenceAndDifferentStartsAreNot()
    {
        await Destination();
        var walk = Walk();
        var same = walk with
        {
            Title = "  winter   WALKS ", Venue = "lake  park",
            Start = walk.Start.ToOffset(TimeSpan.FromHours(-5)), End = walk.End.ToOffset(TimeSpan.FromHours(3))
        };
        var later = walk with { Start = walk.Start.AddDays(1), End = walk.End.AddDays(1) };
        var result = Preview(EventFile.Document(Feed(Ten, One, same, later)));
        Assert.Equal(0, result.Exit);
        Assert.Equal((1, 0, 1, 0, 0, 0), Totals(result.Counts));
    }

    [Fact]
    public async Task L2_259_3_EachSourceKeepsItsOwnEvidence()
    {
        await Destination(TransferSite.Approved(Two));
        var result = Preview(EventFile.Document(Feed(Ten, One, Walk()), Feed(Ten, Two, Walk())));
        Assert.Equal((1, 0, 1, 0, 0, 0), Totals(result.Counts));
    }

    [Fact]
    public async Task L2_261_3_FormerAddressesResolveAndUnapprovedSourcesAreSkipped()
    {
        const string moved = "https://moved.example.org/c?v=2", former = "https://moved.example.org/c?v=1";
        var disabled = TransferSite.Approved("https://off.example.org/c");
        disabled.Active = false;
        var draft = TransferSite.Approved("https://draft.example.org/c");
        draft.Approved = false;
        await site.Seed(TransferSite.Approved(moved, formerly: former),
            TransferSite.Row(former, new(former, Ten, null, null, [Walk()])), disabled, draft);

        var result = Preview(EventFile.Document(Feed(Ten, former, Walk()),
            Feed(Ten, "https://off.example.org/c", Walk()), Feed(Ten, "https://draft.example.org/c", Walk())));
        Assert.Equal(5, result.Exit);
        Assert.Equal((0, 0, 1, 0, 0, 2), Totals(result.Counts));
        Assert.Contains("disabled_source", result.Error);
        Assert.Contains("unapproved_source", result.Error);
        Assert.DoesNotContain("off.example.org", result.Error);
    }

    [Fact]
    public async Task L2_261_4_LocalCalendarsImportLocallyWhenApproved()
    {
        await site.Seed(TransferSite.Approved(One, "local-program"));
        var result = Preview(EventFile.Document(Feed(Ten, One, Walk())));
        Assert.Equal((0, (1L, 0L, 0L, 0L, 0L, 0L)), (result.Exit, Totals(result.Counts)));
    }

    [Fact]
    public async Task L2_260_1_AnInvalidFileIsRejectedBeforeComparison()
    {
        await Destination();
        var bad = Feed(Eleven, One, Walk(-1));
        var result = Preview(EventFile.Document(bad));
        Assert.Equal(2, result.Exit);
        Assert.Contains("price", result.Error);
    }

    // GitHub Actions supplies a disposable SQL Server.
    [Fact]
    public async Task L2_261_1_ProductionPreviewNeedsOnlyTheReaderRoleAndPublicationGrants()
    {
        if (Environment.GetEnvironmentVariable("OGGIO_TEST_SQL") is not { Length: > 0 }) return;
        await using var server = await TestSqlServer.Create();
        await server.Execute(File.ReadAllText(TestSqlServer.Repository("infra/transfer-roles.sql")));
        await server.Execute("CREATE USER reader WITHOUT LOGIN; ALTER ROLE oggio_transfer_reader ADD MEMBER reader;");
        await using (var db = server.Db())
        {
            db.AddRange(TransferSite.Approved(One, "local-program"), TransferSite.Approved(Two, "local-program", published: true));
            await db.SaveChangesAsync();
        }
        (site.Server, site.User) = (server.ConnectionString, "reader");
        var result = Preview(EventFile.Document(Feed(Ten, One, Walk()), Feed(Ten, Two, Walk())), "--production");
        Assert.Equal((5, (1L, 0L, 0L, 0L, 0L, 1L)), (result.Exit, Totals(result.Counts)));
        Assert.Contains("publication_not_granted", result.Error);
    }
}
