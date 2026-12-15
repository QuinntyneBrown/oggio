using Oggio.Application.Discovery;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class CalendarIndex
{
    private sealed record Referral(Uri Address, DateOnly LocalDay, bool Repeats, string Title)
        : CalendarLink(Address, LocalDay, Repeats)
    {
        internal bool Upcoming(DateOnly first) => LocalDay.DayNumber - first.DayNumber is >= 0 and < 30;
    }

    private sealed record VenueLink(Uri Address, DateOnly? Visit) : CalendarLink(Address, Visit, false)
    {
        // A matching schedule parameter can locate the right page but does
        // not independently confirm that the performance is still on.
        public override bool PublishesSchedule() => false;
    }

    private static bool NamesVenue(string text, string venue)
    {
        var i = text.IndexOf(venue, StringComparison.OrdinalIgnoreCase);
        var end = i + venue.Length;
        return i >= 0 && (i == 0 || !char.IsLetterOrDigit(text[i - 1])) &&
            (end == text.Length || !char.IsLetterOrDigit(text[end]));
    }

    public bool ReferencesVenue(CalendarLink[] links, DateOnly first) =>
        links.OfType<Referral>().Any(link => link.Upcoming(first));

    // The schedule identifier and full local start must agree, including
    // when the two publishers encode the colons differently.
    private static string? Schedule(Uri link) => CitySession().IsMatch(link.Query)
        ? link.Query.Replace("%253A", ":").Replace("%3A", ":") : null;

    internal static bool SameSchedule(Uri left, Uri right) =>
        Schedule(left) is { } key && Schedule(right) == key;

    internal static DateTimeOffset? SessionStart(Uri link, string zone) => Schedule(link) is { } key
        ? Facts.ParseDate(key.Substring("?eventdate=".Length, 19), zone) : null;

    public CalendarLink[] Resolve(Source source, CalendarLink[] links, string html, DateOnly first)
    {
        if (source.Guide is not { Approved: true, VenueCalendar: { } policy } ||
            policy.Url.IdnHost != source.Url.IdnHost || !source.Venues.TryGetValue(policy.Venue, out var venue))
            return links;
        using var page = Canonical(html, policy.Url);
        // Responsive layouts can repeat the same venue heading and cards.
        var names = page.QuerySelectorAll("h1").Select(Attendance.WordsIn).Distinct(StringComparer.OrdinalIgnoreCase);
        if (names.ToArray() is not [var name] ||
            !name.Equals(policy.Venue, StringComparison.OrdinalIgnoreCase)) return links;
        var cards = Links(page, policy.Url, source.Url, policy.DetailPath)
            .Select(card => (card.Url, Key: Schedule(card.Url), Title: Attendance.WordsIn(card.Anchor)))
            .Where(card => card.Key != null).Distinct().ToLookup(card => card.Key);
        return links.Select(ResolveOne).ToArray();

        CalendarLink ResolveOne(CalendarLink link)
        {
            if (link is not Referral referral || !referral.Upcoming(first) ||
                Schedule(link.Url) is not { } schedule || cards[schedule].ToArray() is not [var match] ||
                !match.Title.Equals(referral.Title, StringComparison.OrdinalIgnoreCase) ||
                SessionStart(match.Url, source.Zone) is not { } start)
                return link;
            return new VenueLink(match.Url, link.Day)
            {
                Slot = new(match.Title, start, Venue: venue.Name ?? policy.Venue)
            };
        }
    }
}
