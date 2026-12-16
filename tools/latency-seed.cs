// Seeds a fresh, isolated store with synthetic discovery data for the API latency run (L2-097): 50 feeds of
// 500 listings, and a registry naming those 50 feeds. No real publisher, address or household is involved.
// Usage: dotnet run tools/latency-seed.cs <database-path> <sources.json to write>
#:property PublishAot=false
#:project ../backend/src/Oggio.Infrastructure/Oggio.Infrastructure.csproj
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

var (path, sourcesFile) = args.Length == 2 ? (args[0], args[1]) : throw new ArgumentException("Pass the database path and the sources.json to write.");
const string zone = "America/Toronto";
var sources = Enumerable.Range(0, 50).Select(n => new Source(
    "Toronto", "ical", new($"https://library-{n}.example.org/calendar"), zone, true, "https://example.org/terms", [])).ToArray();
var registry = new Registry(sources);
await File.WriteAllTextAsync(sourcesFile, JsonSerializer.Serialize(registry));
await using (var check = File.OpenRead(sourcesFile)) Registry.Read(check); // The API loads this file, so it must be valid.

var services = new ServiceCollection();
var sql = Environment.GetEnvironmentVariable("OGGIO_LATENCY_SQL");
if (path == "--sql" && (sql is null || !System.Text.RegularExpressions.Regex.IsMatch(sql,
    @"^Server=127\.0\.0\.1,1433;Database=Latency[a-f0-9]{32};User Id=sa;Password=Ci-[a-f0-9]{32};TrustServerCertificate=True\z")))
    throw new ArgumentException("Expected a disposable loopback SQL Server database.");
services.AddOggioData(path == "--sql" ? sql : null, path, registry);
await using var provider = services.BuildServiceProvider();
await using var scope = provider.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
await db.Database.MigrateAsync();
using var index = new PublicCalendarIndex(TimeProvider.System, registry);
var store = new FeedStore(db, index);
var now = DateTimeOffset.UtcNow;
foreach (var source in sources)
{
    // Spread over the next 30 days, with day zero starting within the next three hours.
    var listings = Enumerable.Range(0, 500).Select(i =>
    {
        var start = now.AddDays(i % 30).AddMinutes(30 + i / 30 * 10);
        return new Listing("Swim session " + i, start, start.AddHours(1), source.Url.Host, 43.6532, -79.3832,
            new Uri(source.Url, "/" + i).AbsoluteUri, 0, 0, 12, ["Swimming"], now);
    }).ToArray();
    await store.Put(new(source.Url.AbsoluteUri, now, null, null, listings), default);
}
db.ChangeTracker.Clear();
if (await db.Feeds.CountAsync() != sources.Length) throw new InvalidOperationException("Unexpected feed count.");
foreach (var source in sources)
    if ((await store.Find(source.Url.AbsoluteUri, default))?.Listings.Length != 500)
        throw new InvalidOperationException("Unexpected listing count.");
Console.WriteLine($"Confirmed 50 feeds of 500 listings on {db.Database.ProviderName}");
