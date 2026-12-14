using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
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
        if (!visible.Contains(summary, StringComparison.Ordinal) || Attendance.Unavailable(visible) ||
            Attendance.AgeLimited(visible)) yield break;
        var text = card.Title + " " + description;
        var reviewed = card.Has("exhibition") && detail.Series.FamilyAdmission.ContainsKey(card.Venue);
        if (item.MinAge > 17 || Attendance.AgeLimited(text) || Attendance.AgeLimited(card.Description) ||
            !reviewed && !(card.Has("event-kids-family") &&
                (Attendance.Unrestricted(text) || FamilyProgramme().IsMatch(text)))) yield break;

        var rows = PublishedSessions.Read(page, detail.Zone, from, through);
        if (rows.Length == 0 || !rows.Any(d => d.Start == card.Start) || rows[^1].End != through ||
            card.Has("classes-and-workshops") && !WorkshopHours.Agrees(description, detail.Zone, rows)) yield break;
        var tags = activities?.InFields(description.Split('\n')) ?? [];
        var category = card.Has("exhibition") ? "Exhibition" : card.Has("theatre-opera") ? "Theatre" :
            card.Has("film-media") ? "Movies" : card.Has("markets") ? "Markets" : "Family";
        foreach (var (start, end) in rows)
        {
            if (Facts.Make(detail, item.Name, card.Venue, card.Url.AbsoluteUri, start, end, card.Latitude,
                card.Longitude, item.Price, item.MinAge, item.MaxAge) is not { } session) continue;
            yield return session with
            {
                Provider = "Destination Toronto", Category = string.Join(", ", tags.Prepend(category).Distinct()),
                Audience = "Family programme · confirm age limits and tickets", ChildRequired = item.MaxAge < 18,
                Tags = [.. tags, .. card.Tags]
            };
        }
    }

    private static bool Close(JsonNode? node, double coordinate) =>
        node is JsonValue value && value.TryGetValue<double>(out var number) &&
        Math.Abs(number - coordinate) < .0001;
}
