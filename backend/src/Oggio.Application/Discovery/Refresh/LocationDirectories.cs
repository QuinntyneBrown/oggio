using System.Collections.Concurrent;
using System.Text;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

public record IndoorLocation(string Street, Uri Page, bool Arena, bool Pool, bool Alert);
public record LocationDirectory(IndoorDirectory Policy, DateTimeOffset At, IReadOnlyDictionary<string, IndoorLocation> Sites);

public interface ILocationCalendar : IEventAdapter
{
    LocationDirectory? Directory(IndoorDirectory policy, string content, DateTimeOffset at);
    (IEnumerable<Listing> Listings, DateTimeOffset? GeneratedAt) Read(Source source, string content,
        LocationDirectory? locations);
}

// Share a parsed, public directory (including a failed read) only within
// the current refresh pass. Never keep HTML or reuse an earlier notice.
public sealed class LocationDirectories
{
    private readonly ConcurrentDictionary<IndoorDirectory, Lazy<Task<LocationDirectory?>>> pages = new();

    internal Task<LocationDirectory?> Read(Source source, IFetcher fetch, ILocationCalendar reader,
        TimeProvider clock, CancellationToken token)
    {
        if (source.IndoorLocations is not { Approved: true } policy) return Task.FromResult<LocationDirectory?>(null);
        return pages.GetOrAdd(policy, _ => new Lazy<Task<LocationDirectory?>>(Download)).Value;

        async Task<LocationDirectory?> Download()
        {
            try
            {
                var endpoint = source with { Url = policy.Url, Terms = policy.Terms, IndoorLocations = null };
                var result = await fetch.Read(endpoint, null, token);
                return result?.Body is { } content && Encoding.UTF8.GetByteCount(content) <= 512 * 1024
                    ? reader.Directory(policy, content, clock.GetUtcNow()) : null;
            }
            catch (Exception error) when (!token.IsCancellationRequested &&
                error is HttpRequestException or InvalidDataException or OperationCanceledException)
            {
                return null;
            }
        }
    }
}
