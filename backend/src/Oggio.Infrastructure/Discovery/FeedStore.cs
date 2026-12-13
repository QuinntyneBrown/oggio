using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
namespace Oggio.Infrastructure.Discovery;

public sealed class FeedStore(FamilyDb db, TimeProvider clock) : IFeedStore, IListings
{
    private static FeedSnapshot Decode(FeedRow row) => JsonSerializer.Deserialize<FeedSnapshot>(row.Data)!;
    public async Task<FeedSnapshot?> Find(string url, CancellationToken token) =>
    await db.Feeds.FindAsync([url], token) is { } row ? Decode(row) : null;
    public async Task Put(FeedSnapshot snapshot, CancellationToken token)
    {
        var data = JsonSerializer.Serialize(snapshot);
        if (await db.Feeds.FindAsync([snapshot.Source], token) is { } row) row.Data = data;
        else db.Add(new FeedRow { Id = snapshot.Source, Data = data });
        await db.SaveChangesAsync(token);
    }
    public async Task<Listing[]> Read(CancellationToken token)
    {
        var rows = await db.Feeds.AsNoTracking().ToListAsync(token);
        return Verification.Merge(rows.Select(Decode), clock.GetUtcNow());
    }
}
