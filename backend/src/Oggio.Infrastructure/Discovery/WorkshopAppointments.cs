using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalVenueAdapter
{
    // These are appointments inside a broader published day. The independent
    // guide supplies starts only. Every one must fall inside a calendar row.
    private IEnumerable<Listing> Appointments(Source detail, Run run, IDocument page,
        SchemaAdapter.ScheduledEvent item, string summary, string visible, DateTimeOffset from, DateTimeOffset through)
    {
        var card = run.Card;
        if (detail.Series?.Schedule is not { Approved: true } || !card.Has("classes-and-workshops") ||
            !card.Has("event-kids-family") || run.Times[0] != from ||
            !run.Times.Contains(card.Start) || WorkshopHours.Hours(summary) != null ||
            WorkshopAges().Matches(summary) is not [var limits] ||
            !int.TryParse(limits.Groups[1].Value, out var min) || !int.TryParse(limits.Groups[2].Value, out var max) ||
            min > max || max > 17 || item.MinAge > min || item.MaxAge < max ||
            Attendance.AgeLimited(card.Title) || Attendance.AgeLimited(summary.Remove(limits.Index, limits.Length)) ||
            Attendance.AgeLimited(visible.Replace(summary, "", StringComparison.Ordinal)) ||
            Attendance.AgeLimited(card.Description.Replace(limits.Value, "", StringComparison.Ordinal))) yield break;
        var rows = PublishedSessions.Read(page, detail.Zone, from, through);
        if (rows.Length == 0 || rows[0].Start != from || rows[^1].End != through ||
            run.Times.Any(t => rows.Count(row => row.Start <= t && t < row.End) != 1)) yield break;
        var tags = activities?.InFields([summary]) ?? [];
        foreach (var at in run.Times)
        {
            var window = rows.Single(row => row.Start <= at && at < row.End);
            if (Facts.Make(detail, item.Name, card.Venue, card.Url.AbsoluteUri, at, window.End,
                card.Latitude, card.Longitude, item.Price, min, max, unknownEnd: true) is not { } session) continue;
            yield return session with
            {
                Provider = "Destination Toronto", Category = string.Join(", ", tags.Prepend("Workshop")),
                ProgrammeWindow = new(window.Start, window.End),
                Audience = $"Ages {min}–{max} · confirm age cutoff, registration and finish time",
                ChildRequired = true, Tags = tags
            };
        }
    }

    [GeneratedRegex(@"\bages? (\d{1,2}) *(?:-|–|to) *(\d{1,2})\b(?! *(?:months?|mos?\.|weeks?))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WorkshopAges();
}
