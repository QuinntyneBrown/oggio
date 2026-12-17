namespace Oggio.Application.Discovery;

// Only these public subscriptions may supply a library event.
public sealed record PublicLibrary(string City, string Host, string Provider)
{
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

    public static PublicLibrary? For(Source source) =>
        source is { Format: "library-ical", Zone: "America/Toronto",
            Url: { Scheme: "https", IsDefaultPort: true, UserInfo.Length: 0, AbsolutePath: "/feeds" } }
            ? Approved.SingleOrDefault(entry => entry.City == source.Region && entry.Host == source.Url.Host)
            : null;
}
