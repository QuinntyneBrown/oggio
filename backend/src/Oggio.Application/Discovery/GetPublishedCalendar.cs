using System.Security.Cryptography;
using MediatR;

namespace Oggio.Application.Discovery;

public sealed record GetPublishedCalendar(PublicLibrary? Library = null) : IRequest<PublishedCalendar?>;

public sealed record PublishedCalendar(byte[] Bytes, string Tag, DateTimeOffset RecheckAt);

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
    private sealed class Entry
    {
        public readonly SemaphoreSlim Gate = new(1);
        public PublishedCalendar? Current;
        public DateTimeOffset Retry;
    }

    private readonly Entry toronto = new();
    private readonly Dictionary<PublicLibrary, Entry> libraries = PublicLibrary.Approved.ToDictionary(item => item, _ => new Entry());

    public async Task<PublishedCalendar?> Read(IFeedStore feeds, CancellationToken token, PublicLibrary? library = null)
    {
        var entry = library == null ? toronto : libraries.GetValueOrDefault(library);
        if (entry == null) return null;
        await entry.Gate.WaitAsync(token);
        try
        {
            var now = clock.GetUtcNow();
            if (now < entry.Retry) return null;
            if (entry.Current != null && now < entry.Current.RecheckAt) return entry.Current;
            entry.Current = null;
            try
            {
                var file = await CalendarExport.Create(registry, feeds, now, token, library);
                var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
                var tomorrow = TimeZoneInfo.ConvertTime(now, zone).Date.AddDays(1);
                DateTimeOffset midnight = TimeZoneInfo.ConvertTimeToUtc(tomorrow, zone);
                var until = new[] { now.AddMinutes(15), midnight, file.ExpiresAt }.Min();
                if (until <= clock.GetUtcNow()) return null;
                entry.Current = new(file.Bytes, Convert.ToHexString(SHA256.HashData(file.Bytes)), until);
                return entry.Current;
            }
            catch (InvalidDataException)
            {
                // A new installation can still be loading its initial calendars.
                entry.Retry = clock.GetUtcNow().AddSeconds(20);
                return null;
            }
        }
        finally
        {
            entry.Gate.Release();
        }
    }

    public void Dispose()
    {
        toronto.Gate.Dispose();
        foreach (var entry in libraries.Values) entry.Gate.Dispose();
    }
}
