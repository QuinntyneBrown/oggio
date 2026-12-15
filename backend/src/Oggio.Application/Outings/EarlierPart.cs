using System.Globalization;
using System.Text.RegularExpressions;
using Oggio.Domain;

namespace Oggio.Application.Outings;

// Evidence for a question to ask the organizer. Part numbers alone do
// not establish prerequisites or let one class inherit another's ages.
public sealed partial record EarlierPart(string Title, DateTimeOffset Start, string Url)
{
    [GeneratedRegex(@"\bpart +(?<number>[1-9][0-9]?)(?: +of +[1-9][0-9]?)?(?: *\([^()]+\)| *[:–—-] +.+)?\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Numbered();

    [GeneratedRegex(@" +(?:\((?:ages? +)?[0-9]{1,2}\+?\)|(?:ages? +)?[0-9]{1,2}\+)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AgeSuffix();

    private sealed record Part(Listing Event, string Series, int Number, string Origin);

    private static IEnumerable<Part> NumberedSessions(IEnumerable<Listing> items, DateTimeOffset now)
    {
        foreach (var item in items)
        {
            if (item.Start <= now || item.HoursUncertain || item.RegistrationClosed(now) || item.StartConflict != null ||
                item.Title.Length > 240 || Numbered().Match(item.Title) is not { Success: true } marker ||
                !Uri.TryCreate(item.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps ||
                url.UserInfo.Length > 0 || !url.IsDefaultPort) continue;
            var prefix = item.Title[..marker.Index].TrimEnd(' ', ',', ':', '-', '–', '—');
            var series = AgeSuffix().Replace(prefix, "").Normalize().Trim().ToUpperInvariant();
            if (series.Length < 4 || !series.Any(char.IsLetter)) continue;
            yield return new(item, series, int.Parse(marker.Groups["number"].Value, CultureInfo.InvariantCulture),
                url.IdnHost);
        }
    }

    internal static Dictionary<Listing, EarlierPart> Index(Listing[] events, DateTimeOffset now)
    {
        var result = new Dictionary<Listing, EarlierPart>(ReferenceEqualityComparer.Instance);
        var groups = NumberedSessions(events, now)
            .GroupBy(x => (x.Series, x.Origin, x.Event.Provider, x.Event.Venue, x.Event.Latitude, x.Event.Longitude));
        foreach (var group in groups)
        {
            var parts = group.ToLookup(p => p.Number, p => p.Event);
            foreach (var part in group.Where(p => p.Number > 1))
            {
                if (parts[part.Number - 1].Take(2).ToArray() is not [var prior] ||
                    prior.UnknownEnd || prior.Start >= prior.End || prior.End > part.Event.Start ||
                    prior.MinAge > part.Event.MaxAge || prior.MaxAge < part.Event.MinAge ||
                    prior.Url == part.Event.Url) continue;
                result[part.Event] = new(prior.Title, prior.Start, prior.Url);
            }
        }
        return result;
    }
}
