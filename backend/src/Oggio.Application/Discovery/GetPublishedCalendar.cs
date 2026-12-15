using System.IO.Compression;
using System.Security.Cryptography;
using MediatR;

namespace Oggio.Application.Discovery;

public sealed record GetPublishedCalendar(PublicLibrary? Library = null) : IRequest<PublishedCalendar?>;

// Compress once per file. Doing it for every response can use a whole container's CPU.
public sealed record PublishedCalendar(byte[] Bytes, byte[] Gzip, string Tag, DateTimeOffset RecheckAt)
{
    internal FeaturedEvent[] Candidates { get; init; } = [];
    public FeaturedEvent? FeaturedAt(DateTimeOffset now) =>
        now < RecheckAt ? Candidates.FirstOrDefault(item => item.Start > now && item.ExpiresAt > now) : null;
}

public sealed class GetPublishedCalendarHandler(PublishedCalendarCache cache, IFeedStore store)
    : IRequestHandler<GetPublishedCalendar, PublishedCalendar?>
{
    public Task<PublishedCalendar?> Handle(GetPublishedCalendar request, CancellationToken token) =>
        cache.Read(store, token, request.Library);
}

// One shared entry per calendar per replica. Cache only approved, public data.
// Do not retain the scoped database service.
public sealed class PublishedCalendarCache(Registry registry, TimeProvider clock) : IDisposable
{
    // Other replicas and the refresh job share only the database. Check its small revisions
    // this often, and read whole calendars again only after a change.
    public static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(30);

    private sealed record Saved(PublishedCalendar File, DateTimeOffset?[] Revisions, DateTimeOffset NextCheck);

    private sealed class Entry
    {
        public readonly SemaphoreSlim Gate = new(1);
        public volatile Saved? Current;
        public DateTimeOffset Retry;
    }

    private readonly Entry toronto = new();
    private readonly Dictionary<PublicLibrary, Entry> libraries = PublicLibrary.Approved.ToDictionary(item => item, _ => new Entry());

    public async Task<PublishedCalendar?> Read(IFeedStore feeds, CancellationToken token, PublicLibrary? library = null)
    {
        var entry = library == null ? toronto : libraries.GetValueOrDefault(library);
        if (entry == null) return null;
        token.ThrowIfCancellationRequested();
        if (entry.Current is { } ready && clock.GetUtcNow() < ready.File.RecheckAt)
        {
            if (clock.GetUtcNow() < ready.NextCheck) return ready.File;
            // One request checks for a newer calendar. The others keep using this valid file.
            if (!await entry.Gate.WaitAsync(0, token)) return ready.File;
        }
        else await entry.Gate.WaitAsync(token);
        try
        {
            var now = clock.GetUtcNow();
            if (now < entry.Retry) return null;
            var saved = entry.Current is { } current && now < current.File.RecheckAt ? current : null;
            if (saved != null && now < saved.NextCheck) return saved.File;
            try
            {
                // Read revisions before the calendars. A refresh in between is then found by the next check.
                var urls = CalendarExport.Sources(registry, library).Select(source => source.Url.AbsoluteUri).ToArray();
                var revisions = await feeds.Revisions(urls, token);
                if (saved != null && revisions.SequenceEqual(saved.Revisions))
                {
                    entry.Current = saved with { NextCheck = now + CheckEvery };
                    return saved.File;
                }
                var file = await CalendarExport.Create(registry, feeds, now, token, library);
                var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
                var tomorrow = TimeZoneInfo.ConvertTime(now, zone).Date.AddDays(1);
                DateTimeOffset midnight = TimeZoneInfo.ConvertTimeToUtc(tomorrow, zone);
                var until = new[] { now.AddMinutes(15), midnight, file.ExpiresAt }.Min();
                entry.Current = null;
                if (until <= clock.GetUtcNow()) return null;
                var next = new PublishedCalendar(file.Bytes, Compress(file.Bytes), Convert.ToHexString(SHA256.HashData(file.Bytes)), until)
                {
                    Candidates = file.Candidates
                };
                entry.Current = new(next, revisions, now + CheckEvery);
                return next;
            }
            catch (InvalidDataException)
            {
                // A new installation can still be loading its initial calendars.
                entry.Current = null;
                entry.Retry = clock.GetUtcNow().AddSeconds(20);
                return null;
            }
            catch (Exception) when (saved != null && !token.IsCancellationRequested)
            {
                // A brief database failure does not shorten the file's published lifetime.
                entry.Current = saved with { NextCheck = now + CheckEvery };
                return saved.File;
            }
        }
        finally
        {
            entry.Gate.Release();
        }
    }

    private static byte[] Compress(byte[] bytes)
    {
        using var result = new MemoryStream();
        using (var gzip = new GZipStream(result, CompressionLevel.Optimal)) gzip.Write(bytes);
        return result.ToArray();
    }

    public void Dispose()
    {
        toronto.Gate.Dispose();
        foreach (var entry in libraries.Values) entry.Gate.Dispose();
    }
}
