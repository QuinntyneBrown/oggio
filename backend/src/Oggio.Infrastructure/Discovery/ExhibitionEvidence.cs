using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalVenueAdapter
{
    private sealed record Exhibition(Uri Page, string Title, string Venue, DateOnly First, DateOnly Last,
        string DateLabel, string Fee, string Official);

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex TitleWords();

    private static string Words(string value) =>
        string.Join(' ', TitleWords().Matches(value.ToUpperInvariant()).Select(m => m.Value));

    // Removal of a location suffix alone is never evidence of another
    // title. Use the resulting words only as a key into the second guide.
    private static string? ExhibitionKey(string title, string venue)
    {
        var split = title.LastIndexOf(" at ", StringComparison.OrdinalIgnoreCase);
        if (split <= 0) return null;
        var label = Words(title[(split + 4)..]);
        var location = Words(venue);
        var initials = string.Concat(location.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(s => s[0]));
        var key = Words(title[..split]);
        return key.Contains(' ') && (label == location || initials.Length >= 2 && label == initials) ? key : null;
    }

    public bool MayNeedCompanion(CalendarLink link) => link is Run { Times.Length: 0 } run &&
        run.Card.Has("exhibition") && ExhibitionKey(run.Card.Title, run.Card.Venue) != null;

    public async Task<Listing[]> Sessions(Source detail, CalendarLink link, string content, Func<Uri, Task<string>> read)
    {
        var items = Sessions(detail, link, content).ToArray();
        if (items.Length == 0 || !MayNeedCompanion(link) ||
            detail.Series?.Companion is not { Approved: true } policy ||
            items[0].OrganizerUrl is not { } official || items[0].Price == 0 ||
            ExhibitionKey(items[0].Title, items[0].Venue) is not { } key ||
            Words(new Uri(official).Segments[^1]) != key) return items;

        DateOnly Day(DateTimeOffset at) => DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(at, detail.Zone).Date);
        var first = Day(items[0].Start);
        var last = Day(items[^1].End);
        if (first >= last || ExhibitionCard(policy, await read(policy.Url), key, items[0].Venue,
                first, last, official) is not { } card ||
            !ConfirmsExhibition(policy, card, await read(card.Page))) return items;

        var surcharge = Surcharge(card.Fee);
        return [.. items.Select(s => s with
        {
            Title = card.Title, Corroboration = new(card.Page.AbsoluteUri, s.Title),
            TicketQuote = surcharge ?? s.TicketQuote, Price = surcharge == null ? s.Price : null
        })];
    }

    private static Exhibition? ExhibitionCard(CompanionCalendar policy, string html, string key, string venue,
        DateOnly first, DateOnly last, string official)
    {
        using var page = CalendarIndex.Canonical(html, policy.Url);
        if (page.QuerySelectorAll("main h1") is not [var heading] || WordsIn(heading) != venue) return null;
        var dates = FormattableString.Invariant($"{first:MMM d, yyyy} – {last:MMM d, yyyy}");
        var matches = new List<Exhibition>();
        foreach (var (url, _, anchor) in CalendarIndex.Links(page, policy.Url, policy.Url, policy.DetailPath))
        {
            if (url.Query.Length != 0 || anchor.ParentElement?.LocalName != "h3" ||
                anchor.Closest("article.listing .listing-body") is not { } body || UnavailableIn(body) ||
                anchor.Closest("[hidden], [aria-hidden=true], del, template") != null ||
                WordsIn(anchor) is not { Length: > 1 and <= 240 } name || Words(name) != key ||
                anchor.GetAttribute("title") != name || !InPerson(name, venue) || AgeLimited(name) ||
                body.QuerySelectorAll(".listing-date") is not [var period] || WordsIn(period) != dates ||
                body.QuerySelectorAll(".listing-place span") is not [var place] ||
                !Text(place).StartsWith(venue + ", ", StringComparison.Ordinal) ||
                body.QuerySelectorAll(".listing-foot span[title]") is not [var cost] ||
                cost.GetAttribute("title") is not { Length: > 0 and <= 160 } fee ||
                WordsIn(cost) != fee.Replace("CAD $", "CA$", StringComparison.Ordinal)) continue;
            matches.Add(new(url, name, venue, first, last, dates, fee, official));
        }
        return matches is [var hit] ? hit : null;
    }

    private static bool ConfirmsExhibition(CompanionCalendar policy, Exhibition card, string html)
    {
        using var doc = CalendarIndex.Canonical(html, card.Page);
        if (SchemaAdapter.Scheduled(doc).ToArray() is not [var entry] || entry.Name != card.Title ||
            entry.Data["url"]?.ToString() != card.Page.AbsoluteUri ||
            entry.Data["eventStatus"]?.ToString() != "https://schema.org/EventScheduled" ||
            entry.Data["eventAttendanceMode"]?.ToString() != "https://schema.org/OfflineEventAttendanceMode" ||
            entry.Location["name"]?.ToString() != card.Venue ||
            entry.Data["startDate"]?.ToString() != card.First.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ||
            entry.Data["endDate"]?.ToString() != card.Last.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ||
            doc.QuerySelectorAll("main h1") is not [var title] || WordsIn(title) != card.Title ||
            doc.QuerySelectorAll("dl.event-hero-essentials") is not [var panel] ||
            UnavailableIn(panel) || panel.Closest("[hidden], [aria-hidden=true], del") != null ||
            panel.QuerySelectorAll("[hidden], [aria-hidden=true], del").Any(n =>
                n.LocalName != "svg" || WordsIn(n).Length != 0) ||
            panel.QuerySelectorAll("dt").Select(WordsIn).ToArray() is not ["Date & time", "Location", "Tickets"] ||
            panel.QuerySelectorAll("dd") is not [var date, var venue, var fee] || WordsIn(date) != card.DateLabel ||
            venue.QuerySelectorAll("a[href]") is not [var link] || WordsIn(link) != card.Venue ||
            link.GetAttribute("href") != policy.Url.AbsolutePath ||
            string.Concat(fee.ChildNodes.OfType<IText>().Select(t => t.Data)).Trim() != card.Fee) return false;
        // This is an identity comparison against a URL already verified on
        // the primary calendar. No request to the organizer is made.
        var references = doc.QuerySelectorAll("main a[href]").Where(a =>
            WordsIn(a) == "Original organizer listing" && a.Closest("[hidden], [aria-hidden=true], del") == null);
        return references.ToArray() is [var reference] && reference.GetAttribute("href") == card.Official;
    }

    [GeneratedRegex(@"\ACAD (\$\d{1,4}(?:\.\d{2})?) (surcharge on (?:museum |gallery |general )?admission)" +
        @"(?:; (free for members))?\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex SupplementPrice();

    private static TicketQuote? Surcharge(string text)
    {
        var match = SupplementPrice().Match(text);
        if (!match.Success || TicketPrices.Read(match.Groups[1].Value) is not { } value) return null;
        var terms = match.Groups[2].Value + (match.Groups[3].Success ? ", " + match.Groups[3].Value : "");
        return value with { Extras = terms };
    }
}
