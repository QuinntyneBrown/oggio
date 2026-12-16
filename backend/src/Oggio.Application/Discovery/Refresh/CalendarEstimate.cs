using System.Security.Cryptography;
using System.Text;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

public record SourceEstimate(string Id, string Region, string Host, string Format, string Reason, int PageLimit);
public record PublisherEstimate(string Host, int PageLimit);

// Snapshot at one instant. This reports page ceilings for then-due sources.
// A later refresh can cross another due time or a local midnight.
public sealed record CalendarEstimate(DateTimeOffset AsOf, SourceEstimate[] Sources, PublisherEstimate[] Publishers)
{
    public int ToRefresh => Sources.Count(s => s.PageLimit > 0);
    public int PageLimit => Publishers.Sum(p => p.PageLimit);
    public int PolicyLimit => Publishers.Length;
    public int RequestLimit => PageLimit + PolicyLimit;

    public static bool TryMinutes(string text, out int minutes)
    {
        minutes = 0;
        return text.Length is >= 1 and <= 6 &&
            int.TryParse(text, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out minutes) && minutes <= 366 * 24 * 60;
    }

    public static string Id(Source source) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source.Url.AbsoluteUri)))[..10];

    // The short diagnostic ID is a selector, never authorization. Resolve
    // inside the active registry and reject a collision or a disabled entry.
    public static Source? ById(IEnumerable<Source> sources, string id) =>
        id.Length == 10 && Select(sources.ToArray(), id) is [var match] ? match : null;

    // Resolve the entire set in the current region and reach selection.
    // A bad ID must never broaden a refresh or silently trim a requested set.
    public static Source[]? Select(Source[] sources, string selector)
    {
        if (selector.Length > sources.Length * 11L) return null;
        var ids = selector.Split(',');
        var wanted = ids.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (wanted.Count != ids.Length || ids.Any(id => id.Length != 10 || !id.All(char.IsAsciiHexDigit))) return null;
        var selected = sources.Where(s => wanted.Contains(Id(s))).ToArray();
        return selected.Length == ids.Length && selected.All(s => s.Approved) &&
            selected.Select(Id).Distinct().Count() == ids.Length ? selected : null;
    }

    public static async Task<CalendarEstimate> Read(IEnumerable<Source> sources, IFeedStore? store,
        Catalog catalog, DateTimeOffset now, CancellationToken token)
    {
        var plans = new List<SourceEstimate>();
        var hosts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var directories = new HashSet<IndoorDirectory>();
        foreach (var source in sources)
        {
            token.ThrowIfCancellationRequested();
            var reason = "disabled";
            var count = 0;
            if (source.Approved)
            {
                var previous = store == null ? null : await store.Find(source.Url.AbsoluteUri, token);
                reason = RefreshHandler.Check(source, previous, catalog, now).Reason;
                if (reason != "cached")
                {
                    var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, source.Zone).Date);
                    foreach (var (url, size) in Pages(source, first))
                    {
                        // Charge the shared page to the first due source only.
                        if (source.IndoorLocations is { Approved: true } guide && url == guide.Url &&
                            !directories.Add(guide)) continue;
                        count += size;
                        hosts[url.IdnHost] = hosts.GetValueOrDefault(url.IdnHost) + size;
                    }
                }
            }
            plans.Add(new(Id(source), source.Region, source.Url.IdnHost, source.Format, reason, count));
        }
        return new(now, [.. plans], [.. hosts.OrderBy(h => h.Key, StringComparer.Ordinal)
            .Select(h => new PublisherEstimate(h.Key, h.Value))]);
    }

    internal static IEnumerable<(Uri Url, int Count)> Pages(Source s, DateOnly? first)
    {
        if (s.DetailPath != null)
        {
            yield return (s.Url, 1 + CalendarPass.DetailLimit(s));
            if (s.Format == "local-month" && (first == null || first.Value.AddDays(13).Month != first.Value.Month))
                yield return (s.Url, 1);
            if (s.CategoryPath != null) yield return (s.Url, 1);
            foreach (var page in s.DayCards?.AdmissionPages ?? []) yield return (page, 1);
            if (s.Guide is { Approved: true } guide)
            {
                yield return (guide.Url, 2);
                if (guide.VenueCalendar != null) yield return (guide.VenueCalendar.Url, 1);
            }
            if (s.Series?.Schedule is { Approved: true } news) yield return (news.Url, 2);
            if (s.Series?.Companion is { Approved: true } other) yield return (other.Url, CompanionPages.Limit);
            if (s.Series?.Appointments is { Approved: true } venue) yield return (venue.Url, 1);
            if (s.Notices is { Approved: true } changes) yield return (changes.Url, 2);
        }
        else if (s.AccompaniedTeamGames != null && !s.SinglePage) yield return (s.Url, 1 + TeamSchedule.SupplementLimit);
        else if (s.Weekly is { } weekly)
        {
            yield return (weekly.Centre, 1);
            yield return (s.Url, first?.DayOfWeek == DayOfWeek.Monday ? 2 : 3);
        }
        else
        {
            yield return (s.Url, s.Format switch
            {
                "local-schema" when !s.SinglePage => CalendarPass.SchemaPageLimit,
                "toronto-drop-in" => 2,
                "shared-events" or "local-kakiout" => CalendarPass.WindowLimit,
                "local-activenet" => CalendarPass.WindowLimit + CalendarPass.PatternLimit,
                _ => 1
            });
            if (s.Facilities is { Approved: true } facilities)
            {
                yield return (facilities.Indoor, 1);
                yield return (facilities.Notices, 1);
            }
            if (s.IndoorLocations is { Approved: true } guide) yield return (guide.Url, 1);
        }
    }
}
