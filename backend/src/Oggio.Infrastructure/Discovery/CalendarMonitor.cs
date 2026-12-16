using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed class CalendarMonitor(FamilyDb db, TimeProvider clock)
{
    public static FeedHealth? Decode(string? data)
    {
        if (string.IsNullOrWhiteSpace(data)) return null;
        try
        {
            var health = JsonSerializer.Deserialize<FeedHealth>(data);
            return health?.History is { Length: <= 15 } history && history.All(h => h != null) ? health : null;
        }
        catch (JsonException) { return null; }
    }

    public async Task Failure(Source source, string reason, CancellationToken token)
    {
        var key = FeedStore.Id(source.Url.AbsoluteUri);
        var row = await db.Feeds.FindAsync([key], token);
        if (row == null)
        {
            // A first failed attempt has no data revision and no decodable snapshot.
            row = new FeedRow { Id = key, Data = "null" };
            db.Feeds.Add(row);
        }
        // A refresh in this scope may have read the row before an import changed it.
        else await db.Entry(row).ReloadAsync(token);
        row.Revision = Guid.NewGuid();
        row.Health = JsonSerializer.Serialize(FeedHealth.Failed(Decode(row.Health), clock.GetUtcNow(), reason));
        await db.SaveChangesAsync(token);
    }

    public async Task<FeedHealth?> Read(Source source, CancellationToken token)
    {
        var key = FeedStore.Id(source.Url.AbsoluteUri);
        return Decode(await db.Feeds.AsNoTracking().Where(row => row.Id == key)
            .Select(row => row.Health).SingleOrDefaultAsync(token));
    }
}
