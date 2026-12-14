namespace Oggio.Application.Discovery;

// Only these public subscriptions may supply a library card or a published calendar file.
// The event path is the same /event/<numeric UID> used by the publisher's calendar.
public sealed record PublicLibrary(string City, string Host, string Provider)
{
    public string Key => City.ToLowerInvariant();

    public static IReadOnlyList<PublicLibrary> Approved { get; } =
    [
        new("Brampton", "bramlib.libnet.info", "Brampton Library"),
        new("Oakville", "attend.opl.on.ca", "Oakville Public Library"),
        new("Hamilton", "events.hpl.ca", "Hamilton Public Library"),
        new("Cambridge", "ideaexchange.libnet.info", "Cambridge Public Library"),
        new("Ajax", "ajaxlibrary.libnet.info", "Ajax Public Library"),
        new("Middlesex", "middlesex.libnet.info", "Middlesex County Library"),
        new("Waterloo", "calendar.wpl.ca", "Waterloo Public Library")
    ];

    public static bool IsEventLink(Uri url) =>
        url.Query.Length == 0 && url.Fragment.Length == 0 && url.AbsolutePath.StartsWith("/event/", StringComparison.Ordinal)
        && url.AbsolutePath[7..] is { Length: > 0 and <= 12 } id && id.All(char.IsAsciiDigit);

    public static PublicLibrary? For(Source source) =>
        source is { Format: "library-ical", Zone: "America/Toronto",
            Url: { Scheme: "https", IsDefaultPort: true, UserInfo.Length: 0, AbsolutePath: "/feeds" } }
            ? Approved.SingleOrDefault(entry => entry.City == source.Region && entry.Host == source.Url.Host)
            : null;
}
