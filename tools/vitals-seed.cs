// Seeds an empty SQLite store with verified public listings for today, carousels and one published collection,
// for the web vitals run.
// Usage: dotnet run tools/vitals-seed.cs <database-path> <sources.json>
#:property PublishAot=false
#:project ../backend/src/Oggio.Infrastructure/Oggio.Infrastructure.csproj
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Collections;
using Oggio.Application.Discovery;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Collections;
using Oggio.Infrastructure.Discovery;
using SkiaSharp;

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
using var index = new PublicEventIndex(TimeProvider.System, registry);
var store = new FeedStore(db, index);
var listing = new Listing("Family swim at the community pool", start, start.AddHours(1), "Regent Park Aquatic Centre",
    43.6600, -79.3600, "https://www.toronto.ca/community-people/", 0, 0, 12, ["Swimming"], now,
    Audience: "All ages", Category: "Sports", Provider: "Toronto recreation");
// Six more swims give Today's rows something to show beneath the picks (L2-151).
Listing[] listings = [listing, .. Enumerable.Range(1, 6).Select(n => listing with
    { Title = "Open swim " + n, Url = listing.Url + "?session=" + n, Start = start.AddMinutes(n), End = start.AddHours(1).AddMinutes(n) })];
// The collection has swims of its own, later in the week, so that their pictures add nothing to Today.
Listing[] swims = [.. Enumerable.Range(1, 7).Select(n => listing with
    { Title = "Evening swim " + n, Url = listing.Url + "?evening=" + n, Start = start.AddDays(3).AddMinutes(n), End = start.AddDays(3).AddHours(1) })];
await store.Put(new(source.Url.AbsoluteUri, now, null, null, [.. listings, .. swims]), default);

// Fifteen live hand-picked carousels, the most Today shows.
var ids = listings.Select(Verification.EventId).ToArray();
var document = await db.AdminDocuments.SingleAsync(doc => doc.Id == "carousels");
var book = JsonNode.Parse(document.Data)!;
book["Carousels"] = JsonSerializer.SerializeToNode(Enumerable.Range(1, 15).Select(n => new
{
    Id = Guid.NewGuid(), Slug = "row-" + n,
    Draft = new { Kind = "editorial", Size = "standard", Title = "Splash row " + n, Note = "", EventIds = ids, Version = 1, TopUp = "off" },
    History = Array.Empty<object>(), Status = "live"
}));
document.Data = book.ToJsonString();
document.Version = Guid.NewGuid();

// A published collection with a full-size hero and a picture for each event (L2-342 criterion 4).
string Photo(int width, int height)
{
    using var bitmap = new SKBitmap(width, height);
    using (var canvas = new SKCanvas(bitmap))
    {
        canvas.Clear(new SKColor(30, 110, 150));
        using var paint = new SKPaint();
        // Detail, so the file is not unrealistically small.
        for (var x = 0; x < width; x += 24)
            for (var y = 0; y < height; y += 24)
            {
                paint.Color = new SKColor((byte)(x % 255), (byte)(y % 255), (byte)((x + y) % 255));
                canvas.DrawCircle(x, y, 10, paint);
            }
    }
    var id = Guid.NewGuid();
    using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 85);
    db.AdminPhotos.Add(new() { Id = id, Bytes = data.ToArray(), ContentType = "image/jpeg" });
    return id.ToString("N");
}
var catalogueRow = await db.AdminDocuments.SingleOrDefaultAsync(doc => doc.Id == "catalogue");
if (catalogueRow == null) db.AdminDocuments.Add(catalogueRow = new() { Id = "catalogue", Data = JsonSerializer.Serialize(new Catalogue()) });
var catalogue = JsonSerializer.Deserialize<Catalogue>(catalogueRow.Data)!;
foreach (var item in swims)
{
    var cover = Photo(1600, 900);
    catalogue.Edits[Verification.EventId(item)] = AdminEvent.From(item) with { CoverId = cover, Images = [new(cover, "", "Swimmers in a pool", "", "", "", "")] };
}
catalogueRow.Data = JsonSerializer.Serialize(catalogue);
var draft = new CollectionDraft("Open swims", "Warm pools all week", "A swim for everyone.", "open-swims",
    new(Photo(2400, 1000), "Swimmers in a pool", "middle"), new("picked", [.. swims.Select(Verification.EventId)]),
    [new("carousel") { Title = "Everything", Limit = 30 }]);
var collectionId = Guid.NewGuid();
var collections = new CollectionBook
{
    Collections = { new(collectionId, draft) { Live = draft, PublishedAt = now } }, Slugs = { ["open-swims"] = collectionId }
};
db.AdminDocuments.Add(new() { Id = CollectionStore.Id, Data = JsonSerializer.Serialize(collections) });
await db.SaveChangesAsync();
Console.WriteLine($"Seeded {listing.Title} at {TimeZoneInfo.ConvertTime(start, zone):HH:mm}");
