using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class MonthCalendar
{
    [GeneratedRegex(@"\bages?\s+([0-9]{1,2})(?:\s*\+|\s*(?:to|[-–])\s*(\d{1,2})\b|\s+and up\b)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Ages();

    [GeneratedRegex(@"\b(?:not for children|no children|must be accompanied by a paying adult|members only|" +
        @"wait[ -]?list|adults only|restricted to|rescheduled|venue change|minimum age)\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Restrictions();

    private static (int Min, int Max)? Audience(Event e, string description)
    {
        var text = e.Title + " " + description;
        if (Restrictions().IsMatch(text)) return null;
        var ages = Ages().Matches(text);
        if (ages.Count == 0) return AgeLimited(text) ? null : (e.Low, e.High);
        if (ages is not [var range] || AgeLimited(text.Remove(range.Index, range.Length)) ||
            !int.TryParse(range.Groups[1].Value, out var low)) return null;
        var high = 120;
        if (range.Groups[2].Success && !int.TryParse(range.Groups[2].Value, out high)) return null;
        low = Math.Max(e.Low, low);
        high = Math.Min(e.High, high);
        return low < 18 && low <= high ? (low, high) : null;
    }

    private static bool ClockLabel(IElement field, DateTimeOffset at, bool date)
    {
        var text = WordsIn(field);
        if (!date) return TimeOnly.TryParseExact(text, "h:mm tt", English, DateTimeStyles.None, out var end) &&
            end.ToTimeSpan() == at.TimeOfDay;
        return text.Equals(at.ToString("MMMM d @ h:mm tt", English), StringComparison.OrdinalIgnoreCase) ||
            text.Equals(at.ToString("MMMM d, yyyy @ h:mm tt", English), StringComparison.OrdinalIgnoreCase);
    }

    private static bool Visible(IDocument page, Card card, Source source)
    {
        var e = card.Summary;
        if (page.QuerySelectorAll("h1.tribe-events-single-event-title") is not [var title] || WordsIn(title) != e.Title ||
            page.QuerySelectorAll(".tribe-venue") is not [var place] || WordsIn(place) != e.Venue ||
            page.QuerySelectorAll(".tribe-street-address") is not [var street] || WordsIn(street) != e.Street ||
            page.QuerySelectorAll(".tribe-locality") is not [var city] || WordsIn(city) != e.City ||
            page.QuerySelectorAll(".tribe-events-schedule") is not [var schedule] || UnavailableIn(schedule) ||
            schedule.QuerySelectorAll(".tribe-event-date-start") is not [var start] || !ClockLabel(start, e.Start, true) ||
            schedule.QuerySelectorAll(".tribe-event-time") is not [var end] || !ClockLabel(end, e.End, false) ||
            schedule.QuerySelectorAll(".tribe-events-cost") is not [var admission] ||
            page.QuerySelectorAll(".tribe-events-event-cost") is not [var cost] || WordsIn(cost) != WordsIn(admission) ||
            page.QuerySelectorAll(".tribe-events-event-categories a[rel=tag]") is not { Length: > 0 } tags ||
            title.Closest("[hidden], [aria-hidden=true], del") != null) return false;
        var root = new Uri(source.Url, source.DetailPath + "category/");
        var expected = card.Categories.Select(c => new Uri(root, c + "/").AbsoluteUri).ToHashSet();
        if (!expected.SetEquals(tags.Select(t => t.GetAttribute("href") ?? ""))) return false;
        var label = WordsIn(cost);
        if (e.Price == null)
            return card.ConfirmedHours && label.Equals("included in admission", StringComparison.OrdinalIgnoreCase);
        return e.Price == 0 ? label == "Free" :
            TicketPrices.Read(label) is { Minimum: var low, Maximum: var high, Extras: null } &&
            low == e.Price && high == e.Price;
    }

    private static IElement? Details(Source source, Card card, IDocument page)
    {
        if (page.QuerySelectorAll(".tribe-events-single-event-description") is not [var body] ||
            body.Closest("[hidden], [aria-hidden=true], del") != null || UnavailableIn(body) ||
            !InPerson(WordsIn(body), card.Summary.Venue) || !Visible(page, card, source) ||
            SchemaAdapter.Scheduled(page).ToArray() is not [var entry] ||
            Confirm(source, card.Page, entry) != card.Summary) return null;
        return body;
    }

    public IEnumerable<Listing> Sessions(Source detail, CalendarLink link, string content)
    {
        if (link is not Card card || card.Url != detail.Url) return [];
        using var page = CalendarIndex.Canonical(content, detail.Url);
        if (Details(detail, card, page) is not { } body) return [];
        return Single(detail, card, body);
    }

    private Listing[] Single(Source source, Card card, IElement body)
    {
        var e = card.Summary;
        var text = WordsIn(body);
        // A free market can also advertise a paid class in the same entry.
        if (text.Contains('$') || Audience(e, text) is not { } audience ||
            Facts.Make(source, e.Title, e.Venue, null, e.Start, e.End, e.Lat, e.Lon, e.Price,
                audience.Min, audience.Max) is not { } item) return [];
        var tags = topics.InFields(body.QuerySelectorAll("p,li").Select(WordsIn));
        if (e.Price == null)
        {
            if (!card.ConfirmedHours || !text.Contains("included in admission", StringComparison.OrdinalIgnoreCase) ||
                !text.Contains("self-guided", StringComparison.OrdinalIgnoreCase)) return [];
            if (ArtActivity().IsMatch(text)) tags = [.. tags.Union(["Crafts"])];
            if (card.Categories.Contains("museum")) tags = [.. tags.Union(["Museums"])];
        }
        return [item with
        {
            Audience = audience.Max < 120 ? $"Ages {audience.Min}–{audience.Max}" :
                audience.Min > 0 ? $"Ages {audience.Min}+" : "Families",
            ChildRequired = audience.Max < 18, Provider = source.Url.IdnHost,
            Category = string.Join(", ", card.Categories.Select(c => c.Replace('-', ' ')).Union(tags)),
            Tags = tags
        }];
    }

    [GeneratedRegex(@"\b(?:art projects?|create (?:[a-z]+ ){0,2}art|paper crafts?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ArtActivity();
}
