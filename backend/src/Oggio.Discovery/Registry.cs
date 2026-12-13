using Oggio.Application.Discovery;
namespace Oggio.Discovery;

public class Registry
{
    public Source[] Sources { get; set; } = [];
    public bool Valid() => Sources.Length > 0 && Sources.All(s =>
    s.Url is { IsAbsoluteUri: true, Scheme: "https" } && !s.Url.IsLoopback && s.Format is "rss" or "ical" or "jsonld" &&
    TimeZoneInfo.TryFindSystemTimeZoneById(s.Zone, out _) && !string.IsNullOrWhiteSpace(s.Terms) &&
    s.Venues.Values.All(point => point.Length == 2));
}
