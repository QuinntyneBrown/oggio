using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oggio.Application.Discovery;

public sealed record Registry(Source[] Sources)
{
    public static Registry Load(bool includeLocal = false)
    {
        using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "sources.json"));
        var registry = Read(file);
        return includeLocal ? registry : new(registry.Sources.Where(s => !s.Format.StartsWith("local-", StringComparison.Ordinal)).ToArray());
    }

    public static Registry Read(Stream json)
    {
        // The configuration binder can silently drop a source with an empty venues object.
        var registry = JsonSerializer.Deserialize<Registry>(json, new JsonSerializerOptions
        {
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        });
        if (registry is not { Sources.Length: > 0 } || !registry.Sources.All(Valid) ||
            registry.Sources.DistinctBy(s => s.Url.AbsoluteUri).Count() != registry.Sources.Length)
            throw new InvalidDataException("Invalid or duplicate calendar source.");
        return registry;
    }

    private static bool Valid(Source? source) =>
        source is { Url: { IsAbsoluteUri: true, Scheme: "https", IsLoopback: false, UserInfo.Length: 0, Fragment.Length: 0 } } &&
        source.Format is "rss" or "ical" or "library-ical" or "jsonld" or "toronto-drop-in" or "toronto-library" or "613cal" or "shared-events" or "artsdata" or "local-program" or "local-venue" &&
        TimeZoneInfo.TryFindSystemTimeZoneById(source.Zone, out _) && !string.IsNullOrWhiteSpace(source.Region) &&
        Uri.TryCreate(source.Terms, UriKind.Absolute, out var terms) && terms.Scheme == "https" &&
        source.Venues.Values.All(point => point is { Latitude: >= -90 and <= 90, Longitude: >= -180 and <= 180 });
}
