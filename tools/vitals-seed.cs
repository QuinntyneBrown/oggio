// Seeds an empty SQLite store with one verified public listing for today, for the Today web vitals run.
// Usage: dotnet run tools/vitals-seed.cs <database-path> <sources.json>
#:property PublishAot=false
#:project ../backend/src/Oggio.Infrastructure/Oggio.Infrastructure.csproj
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

var (path, sourcesFile) = args.Length == 2 ? (args[0], args[1]) : throw new ArgumentException("Pass the database path and sources.json.");
await using var db = new FamilyDb(new DbContextOptionsBuilder<FamilyDb>().UseSqlite($"Data Source={path};Pooling=False").Options);
await db.Database.MigrateAsync();

var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
var now = DateTimeOffset.UtcNow;
var local = TimeZoneInfo.ConvertTime(now, zone);
// Start two hours from now, but never after 22:00 local: a later start can cross midnight and leave Today empty.
var start = local.Hour >= 20 ? now : now.AddHours(2);
await using var sources = File.OpenRead(sourcesFile);
var all = Registry.Read(sources);
var registry = new Registry(all.Sources.Where(s => !s.Format.StartsWith("local-", StringComparison.Ordinal)).ToArray());
var source = registry.Sources.First(s => s.Approved && s.Format == "toronto-drop-in");
using var index = new PublicCalendarIndex(TimeProvider.System, registry);
var store = new FeedStore(db, index);
var listing = new Listing("Family swim at the community pool", start, start.AddHours(1), "Regent Park Aquatic Centre",
    43.6600, -79.3600, "https://www.toronto.ca/community-people/", 0, 0, 12, ["Swimming"], now,
    Audience: "All ages", Category: "Sports", Provider: "Toronto recreation");
await store.Put(new(source.Url.AbsoluteUri, now, null, null, [listing]), default);
Console.WriteLine($"Seeded {listing.Title} at {TimeZoneInfo.ConvertTime(start, zone):HH:mm}");
