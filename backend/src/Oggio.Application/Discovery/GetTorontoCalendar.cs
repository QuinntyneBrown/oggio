using System.Security.Cryptography;
using MediatR;

namespace Oggio.Application.Discovery;

public sealed record GetTorontoCalendar : IRequest<PublishedCalendar?>;

public sealed record PublishedCalendar(byte[] Bytes, string Tag, DateTimeOffset RecheckAt);

public sealed class GetTorontoCalendarHandler(TorontoCalendarCache cache, IFeedStore store)
    : IRequestHandler<GetTorontoCalendar, PublishedCalendar?>
{
    public Task<PublishedCalendar?> Handle(GetTorontoCalendar request, CancellationToken token) =>
        cache.Read(store, token);
}

// One shared file per replica. Neither the cache key nor the contents depend on a
// request, search, or household. Do not retain the scoped database service.
public sealed class TorontoCalendarCache(Registry registry, TimeProvider clock) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1);
    private PublishedCalendar? current;
    private DateTimeOffset retry;

    public async Task<PublishedCalendar?> Read(IFeedStore feeds, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            var now = clock.GetUtcNow();
            if (now < retry) return null;
            if (current != null && now < current.RecheckAt) return current;
            current = null;
            try
            {
                var file = await TorontoCalendar.Create(registry, feeds, now, token);
                var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");
                var tomorrow = TimeZoneInfo.ConvertTime(now, zone).Date.AddDays(1);
                DateTimeOffset midnight = TimeZoneInfo.ConvertTimeToUtc(tomorrow, zone);
                var until = new[] { now.AddMinutes(15), midnight, file.ExpiresAt }.Min();
                if (until <= clock.GetUtcNow()) return null;
                current = new(file.Bytes, Convert.ToHexString(SHA256.HashData(file.Bytes)), until);
                return current;
            }
            catch (InvalidDataException)
            {
                // A new installation can still be loading its initial calendars.
                retry = clock.GetUtcNow().AddSeconds(20);
                return null;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();
}
