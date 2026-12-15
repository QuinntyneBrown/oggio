// Seeds an empty SQLite store with synthetic discovery data for the API latency run (L2-097): 50 feeds of
// 500 listings, and a registry naming those 50 feeds. No real publisher, address or household is involved.
// Usage: dotnet run tools/latency-seed.cs <database-path> <sources.json to write>
#:property PublishAot=false
#:project ../backend/src/Oggio.Infrastructure/Oggio.Infrastructure.csproj
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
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

await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite($"Data Source={path};Pooling=False").Options);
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
Console.WriteLine("Seeded 50 feeds of 500 listings");
