using System.Runtime.InteropServices;
using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Oggio.Application.Recommendations;

namespace Oggio.Infrastructure.Recommendations;

/// <summary>
/// Events' vectors in the family database (L2-318). Azure SQL finds the nearest with <c>VECTOR_DISTANCE</c>. SQLite
/// compares in memory, which is fast enough for a few thousand events.
/// </summary>
public sealed class EventVectorStore(FamilyDb db, EventVectorCache cache) : IEventVectors
{
    private const int Chunk = 500;

    /// <summary>The floats as little-endian bytes, for a database with no vector type.</summary>
    public static readonly ValueConverter<SqlVector<float>, byte[]> Blob = new(vector => Bytes(vector), bytes => Floats(bytes));

    private static byte[] Bytes(SqlVector<float> vector) => MemoryMarshal.AsBytes(vector.Memory.Span).ToArray();
    private static SqlVector<float> Floats(byte[] bytes) => new(MemoryMarshal.Cast<byte, float>(bytes).ToArray());

    public async Task<float[]?> Find(string eventId, CancellationToken token)
    {
        var row = await db.EventEmbeddings.AsNoTracking()
            .Where(x => x.EventId == eventId && x.Model == EventVector.Model).Select(x => new { x.Vector }).FirstOrDefaultAsync(token);
        return row?.Vector.Memory.ToArray();
    }

    public async Task<Neighbour[]> Nearest(float[] vector, NearestQuery query, CancellationToken token)
    {
        if (!db.Database.IsSqlServer()) return await cache.Nearest(db, vector, query, token);
        var found = await InSql(db, vector, query).ToListAsync(token);
        // Cosine distance is one less the similarity.
        return [.. found.Select(x => new Neighbour(x.EventId, 1 - x.Distance))];
    }

    /// <summary>Azure SQL's search: the cheap filters, then the nearest by <c>VECTOR_DISTANCE</c>, in one query.</summary>
    public static IQueryable<(string EventId, double Distance)> InSql(FamilyDb db, float[] vector, NearestQuery query)
    {
        var (south, north, west, east) = query.Box();
        var after = query.After.UtcTicks;
        var seed = new SqlVector<float>(vector);
        return db.EventEmbeddings.AsNoTracking()
            .Where(x => x.Model == EventVector.Model && x.StartTicks > after &&
                x.Latitude >= south && x.Latitude <= north && x.Longitude >= west && x.Longitude <= east)
            .Select(x => new { x.EventId, x.StartTicks, Distance = EF.Functions.VectorDistance("cosine", x.Vector, seed) })
            .OrderBy(x => x.Distance).ThenBy(x => x.StartTicks).ThenBy(x => x.EventId)
            .Take(query.Take).Select(x => ValueTuple.Create(x.EventId, x.Distance));
    }

    public async Task<Dictionary<string, VectorStamp>> Stamps(CancellationToken token) =>
        await db.EventEmbeddings.AsNoTracking().Select(x => new { x.EventId, x.Model, x.TextHash })
            .ToDictionaryAsync(x => x.EventId, x => new VectorStamp(x.Model, x.TextHash), token);

    public async Task<Dictionary<string, float[]>> ByHash(IReadOnlyCollection<string> hashes, CancellationToken token)
    {
        var found = new Dictionary<string, float[]>();
        foreach (var part in hashes.Chunk(Chunk))
            foreach (var row in await db.EventEmbeddings.AsNoTracking()
                         .Where(x => x.Model == EventVector.Model && part.Contains(x.TextHash))
                         .Select(x => new { x.TextHash, x.Vector }).ToListAsync(token))
                found.TryAdd(row.TextHash, row.Vector.Memory.ToArray());
        return found;
    }

    public async Task Save(IReadOnlyCollection<EventVector> vectors, CancellationToken token)
    {
        var changed = DateTime.UtcNow.Ticks;
        foreach (var part in vectors.DistinctBy(x => x.EventId).Chunk(Chunk))
        {
            var ids = part.Select(x => x.EventId).ToArray();
            var rows = await db.EventEmbeddings.Where(x => ids.Contains(x.EventId)).ToDictionaryAsync(x => x.EventId, token);
            foreach (var vector in part)
            {
                if (!rows.TryGetValue(vector.EventId, out var row))
                {
                    row = new() { EventId = vector.EventId, Model = EventVector.Model, TextHash = vector.TextHash, Vector = new(vector.Vector) };
                    db.EventEmbeddings.Add(row);
                }
                (row.Model, row.TextHash, row.Vector) = (EventVector.Model, vector.TextHash, new(vector.Vector));
                (row.StartTicks, row.Latitude, row.Longitude, row.ChangedTicks) =
                    (vector.Start.UtcTicks, vector.Latitude, vector.Longitude, changed);
            }
            await db.SaveChangesAsync(token);
            db.ChangeTracker.Clear();
        }
        cache.Forget();
    }

    public async Task Remove(IReadOnlyCollection<string> eventIds, CancellationToken token)
    {
        foreach (var part in eventIds.Chunk(Chunk))
            await db.EventEmbeddings.Where(x => part.Contains(x.EventId)).ExecuteDeleteAsync(token);
        cache.Forget();
    }
}

/// <summary>
/// SQLite's vectors, held in memory and compared there. It reads them again only when the table's count or latest
/// change differs, so a repeated request reads two numbers.
/// </summary>
public sealed class EventVectorCache : IDisposable
{
    private sealed record Entry(string EventId, long StartTicks, double Latitude, double Longitude, float[] Unit);
    private sealed record Copy((int Count, long Changed) Stamp, Entry[] Entries);
    private readonly SemaphoreSlim gate = new(1);
    private volatile Copy? current;

    public void Forget() => current = null;

    public async Task<Neighbour[]> Nearest(FamilyDb db, float[] vector, NearestQuery query, CancellationToken token)
    {
        var entries = await Read(db, token);
        var (south, north, west, east) = query.Box();
        var after = query.After.UtcTicks;
        var seed = Unit(vector);
        return [.. entries.Where(x => x.StartTicks > after && x.Latitude >= south && x.Latitude <= north && x.Longitude >= west && x.Longitude <= east)
            .Select(x => (Entry: x, Similarity: Dot(seed, x.Unit)))
            .OrderByDescending(x => x.Similarity).ThenBy(x => x.Entry.StartTicks).ThenBy(x => x.Entry.EventId, StringComparer.Ordinal)
            .Take(query.Take).Select(x => new Neighbour(x.Entry.EventId, x.Similarity))];
    }

    private async Task<Entry[]> Read(FamilyDb db, CancellationToken token)
    {
        var rows = db.EventEmbeddings.AsNoTracking().Where(x => x.Model == EventVector.Model);
        var stamp = (await rows.CountAsync(token), await rows.MaxAsync(x => (long?)x.ChangedTicks, token) ?? 0);
        if (current is { } copy && copy.Stamp == stamp) return copy.Entries;
        await gate.WaitAsync(token);
        try
        {
            if (current is { } done && done.Stamp == stamp) return done.Entries;
            var entries = (await rows.Select(x => new { x.EventId, x.StartTicks, x.Latitude, x.Longitude, x.Vector }).ToListAsync(token))
                .Select(x => new Entry(x.EventId, x.StartTicks, x.Latitude, x.Longitude, Unit(x.Vector.Memory.Span))).ToArray();
            current = new(stamp, entries);
            return entries;
        }
        finally
        {
            gate.Release();
        }
    }

    private static float[] Unit(ReadOnlySpan<float> vector)
    {
        var length = Math.Sqrt(Dot(vector, vector));
        var unit = new float[vector.Length];
        if (length > 0) for (var i = 0; i < vector.Length; i++) unit[i] = (float)(vector[i] / length);
        return unit;
    }

    private static double Dot(ReadOnlySpan<float> one, ReadOnlySpan<float> other)
    {
        var sum = 0d;
        for (var i = 0; i < Math.Min(one.Length, other.Length); i++) sum += one[i] * (double)other[i];
        return sum;
    }

    public void Dispose() => gate.Dispose();
}
