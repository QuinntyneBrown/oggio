using System.Text.Json;
using Microsoft.Data.Sqlite;
using Oggio.Domain;
namespace Oggio.Infrastructure.Transfer;

/// <summary>A listing from the input file, with where it was read and when its source was checked.</summary>
public sealed record StagedListing(int Feed, int Index, DateTimeOffset CheckedAt, DateTimeOffset? GeneratedAt, Listing Item)
{
    public string Path => $"$.feeds[{Feed}].Listings[{Index}]";
}

/// <summary>
/// Holds the validated input, and later the planned rows, in a private temporary SQLite file, so memory
/// use does not grow with the file. Disposing deletes it, whatever happened.
/// </summary>
public sealed class StagedFile : ITransferSink, IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("og-import-");
    private readonly SqliteConnection connection;
    private SqliteTransaction? writing;
    public long Count { get; private set; }

    public StagedFile()
    {
        connection = new(new SqliteConnectionStringBuilder
            { DataSource = System.IO.Path.Combine(folder.FullName, "staged.db"), Pooling = false }.ToString());
        connection.Open();
        Run("PRAGMA journal_mode = OFF; PRAGMA synchronous = OFF; PRAGMA cache_size = -16000; PRAGMA temp_store = FILE;" +
            "CREATE TABLE listing (feed INTEGER, position INTEGER, data TEXT, details TEXT, accepted TEXT, PRIMARY KEY (feed, position));" +
            "CREATE TABLE feed (feed INTEGER PRIMARY KEY, source TEXT, checked TEXT, generated TEXT);" +
            "CREATE INDEX feed_source ON feed (source);" +
            "CREATE TABLE planned (source TEXT PRIMARY KEY, data TEXT);");
        writing = connection.BeginTransaction();
    }

    void ITransferSink.Listing(int feed, int index, Listing item)
    {
        Count++;
        Run("INSERT INTO listing(feed, position, data) VALUES ($a, $b, $c)", feed, index, JsonSerializer.Serialize(item));
    }

    void ITransferSink.Details(int feed, int index, Dictionary<string, string> fields) =>
        Run("UPDATE listing SET details = $a WHERE feed = $b AND position = $c", JsonSerializer.Serialize(fields), feed, index);

    public void AcceptDetails(StagedListing listing) =>
        Run("UPDATE listing SET accepted = $a WHERE feed = $b AND position = $c AND details IS NOT NULL",
            Verification.EventId(listing.Item), listing.Feed, listing.Index);

    public IEnumerable<(string Id, Dictionary<string, string> Fields)> Details()
    {
        using var command = Command("SELECT accepted, details FROM listing WHERE accepted IS NOT NULL ORDER BY accepted, feed, position");
        using var reader = command.ExecuteReader();
        while (reader.Read())
            yield return (reader.GetString(0), JsonSerializer.Deserialize<Dictionary<string, string>>(reader.GetString(1))!);
    }

    void ITransferSink.Feed(FeedHeader header) => Run("INSERT INTO feed VALUES ($a, $b, $c, $d)", header.Index,
        // The same absolute form discovery stores.
        Uri.TryCreate(header.Source, UriKind.Absolute, out var url) ? url.AbsoluteUri : header.Source,
        header.CheckedAt.ToString("O"), header.GeneratedAt?.ToString("O"));

    /// <summary>Ends staging once the whole file has proved valid.</summary>
    public void Seal()
    {
        writing!.Commit();
        writing = null;
    }

    public string[] Sources()
    {
        using var command = Command("SELECT DISTINCT source FROM feed ORDER BY source");
        using var reader = command.ExecuteReader();
        var sources = new List<string>();
        while (reader.Read()) sources.Add(reader.GetString(0));
        return [.. sources];
    }

    /// <summary>The listings of these addresses, in input order.</summary>
    public IEnumerable<StagedListing> Listings(IEnumerable<string> sources)
    {
        foreach (var source in sources)
        {
            using var command = Command("SELECT l.feed, l.position, f.checked, f.generated, l.data FROM feed f " +
                "JOIN listing l ON l.feed = f.feed WHERE f.source = $a ORDER BY l.feed, l.position", source);
            using var reader = command.ExecuteReader();
            while (reader.Read())
                yield return new(reader.GetInt32(0), reader.GetInt32(1), Time(reader.GetString(2)),
                    reader.IsDBNull(3) ? null : Time(reader.GetString(3)), JsonSerializer.Deserialize<Listing>(reader.GetString(4))!);
        }
    }

    private static DateTimeOffset Time(string value) =>
        DateTimeOffset.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Keeps a source's planned imported blocks until the commit.</summary>
    public void Plan(string source, ImportedBlock[] blocks) =>
        Run("INSERT INTO planned VALUES ($a, $b)", source, JsonSerializer.Serialize(blocks));

    public string Planned(string source)
    {
        using var command = Command("SELECT data FROM planned WHERE source = $a", source);
        return (string)command.ExecuteScalar()!;
    }

    private SqliteCommand Command(string sql, params object?[] values)
    {
        var command = connection.CreateCommand();
        command.Transaction = writing;
        command.CommandText = sql;
        for (var i = 0; i < values.Length; i++)
            command.Parameters.AddWithValue("$" + (char)('a' + i), values[i] ?? DBNull.Value);
        return command;
    }

    private void Run(string sql, params object?[] values)
    {
        using var command = Command(sql, values);
        command.ExecuteNonQuery();
    }

    public void Dispose()
    {
        writing?.Dispose();
        connection.Dispose();
        folder.Delete(true);
    }
}
