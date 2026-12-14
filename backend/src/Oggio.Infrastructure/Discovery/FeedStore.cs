using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Domain;
namespace Oggio.Infrastructure.Discovery;

public sealed class FeedStore(FamilyDb db, PublicCalendarIndex index) : IFeedStore, IListings
{
    private static FeedSnapshot Decode(FeedRow row) => JsonSerializer.Deserialize<FeedSnapshot>(row.Data)!;
    // SQL Server's indexed key is limited to 450 characters. Retain the full approved URL in the snapshot.
    private static string Id(string url) => url.Length <= 450 ? url : "sha256:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url)));
    public async Task<FeedSnapshot?> Find(string url, CancellationToken token) =>
    await db.Feeds.FindAsync([Id(url)], token) is { } row ? Decode(row) : null;
    public async Task Put(FeedSnapshot snapshot, CancellationToken token)
    {
        var data = JsonSerializer.Serialize(snapshot);
        var id = Id(snapshot.Source);
        if (await db.Feeds.FindAsync([id], token) is { } row) row.Data = data;
        else db.Add(new FeedRow { Id = id, Data = data });
        await db.SaveChangesAsync(token);
    }
    public Task<Listing[]> Read(CancellationToken token) => index.Read(async cancellation =>
    {
        var rows = await db.Feeds.AsNoTracking().ToListAsync(cancellation);
        return rows.Select(Decode).ToArray();
    }, token);
}
