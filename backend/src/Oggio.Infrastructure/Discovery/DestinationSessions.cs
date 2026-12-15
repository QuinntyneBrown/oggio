using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalVenueAdapter
{
    [GeneratedRegex(@"\b(?:for families|family[ -]friendly|children|kids|little ones|whole family|family and friends)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FamilyProgramme();

    public IEnumerable<Listing> Sessions(Source detail, CalendarLink link, string content)
    {
        if (link is not Run run || link.Url != detail.Url || detail.Series == null ||
            !content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete series page.");
        using var page = new HtmlParser().ParseDocument(content);
        if (CalendarIndex.Restricted(page)) throw new InvalidDataException("Restricted series page.");
        var card = run.Card;
        var events = SchemaAdapter.Scheduled(page).Take(2).ToArray();
        if (events is not [var item] || item.Data["url"]?.ToString() != link.Url.AbsoluteUri ||
            item.Name != card.Title || page.QuerySelectorAll("h1") is not [var heading] || Text(heading) != card.Title ||
            item.Location["name"]?.ToString() != card.Venue || item.Location["geo"] is not JsonObject point ||
            !Close(point["latitude"], card.Latitude) || !Close(point["longitude"], card.Longitude) ||
            Facts.ParseDate(item.Data["startDate"]?.ToString(), detail.Zone) is not { } from || from > card.Start ||
            Facts.ParseDate(item.Data["endDate"]?.ToString(), detail.Zone) is not { } through || through != card.End ||
            item.Data["description"] is not JsonValue value || !value.TryGetValue<string>(out var description) ||
            description.Length > 8192 || Attendance.Unavailable(description) ||
            !Attendance.InPerson(description, card.Venue)) yield break;

        var overviews = page.QuerySelectorAll("h2,h3").Where(h => Text(h) == "Event Overview").Take(2).ToArray();
        if (overviews is not [var overview] || overview.Closest("section") is not { } section) yield break;
        var visible = Attendance.WordsIn(section);
        var summary = string.Join(' ', description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (!visible.Contains(summary, StringComparison.Ordinal) || Attendance.Unavailable(visible)) yield break;
        if (run.Times.Length > 0)
        {
            foreach (var appointment in Appointments(detail, run, page, item, summary, visible, from, through))
                yield return appointment;
            yield break;
        }
        if (Attendance.AgeLimited(visible)) yield break;
        var text = card.Title + " " + description;
        var reviewed = card.Has("exhibition") && detail.Series.FamilyAdmission.ContainsKey(card.Venue);
        if (item.MinAge > 17 || Attendance.AgeLimited(text) || Attendance.AgeLimited(card.Description) ||
            !reviewed && !(card.Has("event-kids-family") &&
                (Attendance.Unrestricted(text) || FamilyProgramme().IsMatch(text)))) yield break;

        var rows = PublishedSessions.Read(page, detail.Zone, from, through);
        if (rows.Length == 0 || !rows.Any(d => d.Start == card.Start) || rows[^1].End != through ||
            card.Has("classes-and-workshops") && !WorkshopHours.Agrees(description, detail.Zone, rows)) yield break;
        var tags = activities?.InFields(description.Split('\n')) ?? [];
        var organizer = OrganizerPage(detail.Series, page, item);
        var starting = StartingPrice(page, card.Title);
        var quote = starting is [var fee] && TicketPrices.Read(fee, starting: true) is { } price &&
            item.Price == price.Minimum ? price : null;
        var category = card.Has("exhibition") ? "Exhibition" : card.Has("theatre-opera") ? "Theatre" :
            card.Has("film-media") ? "Movies" : card.Has("markets") ? "Markets" : "Family";
        foreach (var (start, end) in rows)
        {
            if (Facts.Make(detail, item.Name, card.Venue, card.Url.AbsoluteUri, start, end, card.Latitude,
                card.Longitude, starting.Length == 0 ? item.Price : null, item.MinAge, item.MaxAge) is not { } session) continue;
            yield return session with
            {
                Provider = "Destination Toronto", OrganizerUrl = organizer, TicketQuote = quote,
                Category = string.Join(", ", tags.Prepend(category).Distinct()),
                Audience = "Family programme · confirm age limits and tickets", ChildRequired = item.MaxAge < 18,
                Tags = [.. tags, .. card.Tags]
            };
        }
    }

    private static string[] StartingPrice(IDocument page, string title) =>
        [.. page.QuerySelectorAll("a[data-track=booking][data-item-name]").Where(a =>
            a.GetAttribute("data-item-name") == title && CalendarFrames.Placed(page, a))
            .SelectMany(a => a.ParentElement!.Children.Where(p => p.LocalName == "p" && CalendarFrames.Placed(page, p)))
            .Select(p => string.Concat(p.ChildNodes.OfType<IText>().Select(t => t.Data)).Trim())
            .Where(text => text.StartsWith("From $", StringComparison.OrdinalIgnoreCase))
            .Select(text => text["From ".Length..]).Distinct()];

    // Keep only an unambiguous, event-specific link. Do not issue a request,
    // follow redirects or drop arbitrary query parameters (which can identify
    // a different event). The same link must be present in both representations.
    private static string? OrganizerPage(SeriesPolicy rules, IDocument page, SchemaAdapter.ScheduledEvent item)
    {
        if (!rules.FamilyAdmission.TryGetValue(item.Location["name"]!.ToString(), out var approved) ||
            item.Data["offers"] is not JsonObject offer || offer["url"] is not JsonValue value ||
            !value.TryGetValue<string>(out var href) || !Facts.PublicLink(href) ||
            !Uri.TryCreate(href, UriKind.Absolute, out var url) || url.IdnHost != approved.IdnHost ||
            url.AbsoluteUri != href || url.Fragment.Length != 0 || url.Segments.Length < 3 ||
            url.AbsolutePath == approved.AbsolutePath ||
            url.AbsolutePath.Length > 512 || url.AbsolutePath.Contains("//", StringComparison.Ordinal) ||
            url.AbsolutePath.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('/' or '-' or '_')) ||
            url.Query.Length > 0 && !TrackingOnly().IsMatch(url.Query)) return null;
        var links = page.QuerySelectorAll("a[data-track=booking][data-item-name][href]")
            .Where(a => a.GetAttribute("data-item-name") == item.Name &&
                CalendarFrames.Placed(page, a) && Attendance.WordsIn(a).Length > 0 &&
                !(a.GetAttribute("rel") ?? "").Contains("nofollow", StringComparison.OrdinalIgnoreCase))
            .Select(a => a.GetAttribute("href")).Distinct().Take(2).ToArray();
        return links is [var link] && link == href ? url.GetLeftPart(UriPartial.Path) : null;
    }

    [GeneratedRegex(@"^\?utm_[a-z]+=[A-Za-z0-9_.-]+(?:&utm_[a-z]+=[A-Za-z0-9_.-]+)*\z")]
    private static partial Regex TrackingOnly();

    private static bool Close(JsonNode? node, double coordinate) =>
        node is JsonValue value && value.TryGetValue<double>(out var number) &&
        Math.Abs(number - coordinate) < .0001;
}
