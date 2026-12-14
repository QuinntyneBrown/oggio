namespace Oggio.Application.Discovery;

// Only these public subscriptions may supply a library card or a published calendar file.
// The event path is the same /event/<numeric UID> used by the publisher's calendar.
public sealed record PublicLibrary(string City, string Host, string Provider)
{
    private static readonly PublicLibrary[] Approved =
    [
        new("Brampton", "bramlib.libnet.info", "Brampton Library"),
        new("Oakville", "attend.opl.on.ca", "Oakville Public Library"),
        new("Hamilton", "events.hpl.ca", "Hamilton Public Library"),
        new("Waterloo", "calendar.wpl.ca", "Waterloo Public Library")
    ];

    public static PublicLibrary? For(Source source) =>
        source is { Format: "library-ical", Zone: "America/Toronto",
            Url: { Scheme: "https", IsDefaultPort: true, UserInfo.Length: 0, AbsolutePath: "/feeds" } }
            ? Approved.SingleOrDefault(entry => entry.City == source.Region && entry.Host == source.Url.Host)
            : null;
}
