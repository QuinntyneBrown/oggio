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
        source.Format is "rss" or "ical" or "library-ical" or "jsonld" or "toronto-drop-in" or "toronto-library" or "613cal" or "shared-events" or "artsdata" or "local-program" or "local-venue" or "local-schema" or "local-drop-in" &&
        ValidDetails(source) &&
        (source.AccompaniedTeamGames == null || source.Format == "local-venue" &&
            source.DetailPath == null && source.NewVenues == null && source.Venues.Count == 1 &&
            source.AccompaniedTeamGames is { IsAbsoluteUri: true, Scheme: "https", IsDefaultPort: true,
                UserInfo.Length: 0, Query.Length: 0, Fragment.Length: 0, AbsolutePath.Length: > 1 } policy &&
            policy.IdnHost == source.Url.IdnHost) &&
        (source.NewVenues == null || source.Format is ("local-venue" or "local-schema") && source.NewVenues.Valid) &&
        TimeZoneInfo.TryFindSystemTimeZoneById(source.Zone, out _) && !string.IsNullOrWhiteSpace(source.Region) &&
        Uri.TryCreate(source.Terms, UriKind.Absolute, out var terms) && terms.Scheme == "https" &&
        source.Venues.Values.All(point => point is { Latitude: >= -90 and <= 90, Longitude: >= -180 and <= 180 });

    private static bool ValidDetails(Source source)
    {
        if (source.DetailPath == null) return source.DetailSuffixes == null && source.Guide == null;
        if (source.Format is not ("local-program" or "local-venue" or "local-schema") ||
            !source.Url.IsDefaultPort || source.Url.HostNameType != UriHostNameType.Dns) return false;
        static bool Slug(string part) => part.Length > 0 && part.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
        if (source.Guide is { } guide && (guide.Url is not { IsAbsoluteUri: true, Scheme: "https",
                IsDefaultPort: true, IsLoopback: false, HostNameType: UriHostNameType.Dns,
                UserInfo.Length: 0, Query.Length: 0, Fragment.Length: 0 } ||
            !Uri.TryCreate(guide.Terms, UriKind.Absolute, out var terms) || terms.Scheme != "https" ||
            guide.ArticlePrefix is not { Length: >= 6 and <= 160 } prefix || !prefix.StartsWith('/') ||
            !prefix.EndsWith('-') || !prefix[1..].Split('/').All(Slug))) return false;
        if (source.DetailSuffixes?.All(s => s is { Length: >= 4 and <= 64 } && Slug(s)) == false) return false;
        if (source.DetailPath == "/") return source.DetailSuffixes is { Length: > 0 };
        return source.DetailPath is { Length: > 2 and <= 160 } path && path.StartsWith('/') && path.EndsWith('/') &&
            path[1..^1].Split('/').All(Slug);
    }
}
