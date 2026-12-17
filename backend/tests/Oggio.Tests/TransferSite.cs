using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Oggio.Cli;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Tests;

/// <summary>A local database and a folder for one og test, with the command run in-process.</summary>
internal sealed class TransferSite : IDisposable
{
    public static readonly DateTimeOffset Now = EventFile.Now;
    public string Folder { get; } = Directory.CreateTempSubdirectory("og-site-").FullName;
    public string Database => Path.Combine(Folder, "oggio.db");
    public string File(string name) => Path.Combine(Folder, name);
    public Action<string>? Fault { get; set; }
    public CancellationToken Cancel { get; set; }
    // Set to reach a SQL Server database when a command chooses production.
    public string? Server { get; set; }
    // Set to run the production command with one database role's permissions.
    public string? User { get; set; }
    // Answers og's web requests: listing pages, pictures and Nano Banana. Unset, every request fails the test.
    public Func<HttpRequestMessage, HttpResponseMessage>? Web { get; set; }
    public List<HttpRequestMessage> Requests { get; } = [];
    public string? GeminiKey { get; set; }

    public TransferSite() => TestDatabase.Create(Database);

    public FamilyDb Db() => new(new DbContextOptionsBuilder<FamilyDb>()
        .UseSqlite(new SqliteConnectionStringBuilder { DataSource = Database, Pooling = false }.ToString()).Options);

    public (int Exit, string Out, string Error) Og(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var environment = new CliEnvironment(name => name switch
        {
            "LocalDatabase" => Database,
            "ConnectionStrings:Sql" => "Server=tcp:oggio-test.database.windows.net;Database=oggio",
            "GEMINI_API_KEY" => GeminiKey,
            _ => null
        })
        {
            Clock = new Clock(Now), Cancel = Cancel, Fault = Fault,
            Production = _ => Connect(),
            Http = () => new HttpClient(new Answer(request =>
            {
                Requests.Add(request);
                return Web?.Invoke(request) ?? throw new InvalidOperationException($"Unexpected request to {request.RequestUri}");
            })),
            Pause = (_, _) => Task.CompletedTask
        };
        return (CliHost.Run(args, output, error, environment), output.ToString(), error.ToString());
    }

    private Microsoft.Data.SqlClient.SqlConnection Connect()
    {
        var connection = new Microsoft.Data.SqlClient.SqlConnection(Server);
        if (User != null)
            connection.StateChange += (_, change) =>
            {
                if (change.CurrentState != System.Data.ConnectionState.Open) return;
                using var command = connection.CreateCommand();
                command.CommandText = $"EXECUTE AS USER = '{User}'";
                command.ExecuteNonQuery();
            };
        return connection;
    }

    public static TransferSourceRow Approved(string url, string format = "ical", string? formerly = null, bool published = false) => new()
    {
        Id = FeedStore.Id(url), Url = url, FormerUrl = formerly, Format = format, Active = true, Approved = true,
        Published = published, Revision = Guid.NewGuid()
    };

    public async Task Seed(params object[] rows)
    {
        await using var db = Db();
        db.AddRange(rows);
        await db.SaveChangesAsync();
    }

    public string Write(string name, System.Text.Json.Nodes.JsonNode document)
    {
        var path = File(name);
        System.IO.File.WriteAllText(path, document.ToJsonString());
        return path;
    }

    public static Listing Listing(string title, DateTimeOffset? start = null, decimal? price = 0, DateTimeOffset? verified = null) =>
        new(title, start ?? Now.AddDays(3), (start ?? Now.AddDays(3)).AddHours(1), "Lake Park", 43.65, -79.38,
            "https://example.org/events/walks", price, 4, 120, [], verified);

    public static async Task Save(FamilyDb db, FeedSnapshot snapshot) =>
        await new FeedStore(db, null!).Put(snapshot, default);

    public static FeedRow Row(string url, FeedSnapshot? snapshot, params Oggio.Infrastructure.Transfer.ImportedBlock[] imported) => new()
    {
        Id = FeedStore.Id(url), Data = JsonSerializer.Serialize(snapshot), CheckedAt = snapshot?.CheckedAt,
        Imported = imported.Length == 0 ? null : JsonSerializer.Serialize(imported)
    };

    private sealed class Answer(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
            Task.FromResult(answer(request));
    }

    public void Dispose() => Directory.Delete(Folder, true);
}
