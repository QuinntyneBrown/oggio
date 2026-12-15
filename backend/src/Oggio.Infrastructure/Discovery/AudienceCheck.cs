using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalProgramAdapter
{
    [GeneratedRegex(@">\s+<", RegexOptions.CultureInvariant)]
    private static partial Regex BetweenElements();

    // Only a simultaneous loss of three independent labels indicates a
    // broken sidebar. Keep the complete article, schedule, prices, links,
    // notices and structured data in the comparison. Never store their HTML.
    private static CalendarDetail WithAudienceCheck(Source source, IDocument page, Listing[] items)
    {
        const string group = "[aria-label='Event age groups']";
        const string category = "[aria-label='Event categories']";
        const string access = "[aria-label='This event is accessible']";
        const string hidden = "[hidden],[aria-hidden=true],template,del,s,strike";
        if (page.QuerySelectorAll("main") is not [var main] ||
            main.QuerySelectorAll(".single-event") is not [var article] ||
            article.QuerySelectorAll("h1.event-title") is not [var title] ||
            article.QuerySelectorAll("[aria-label='Event location'] a") is not [var venue] ||
            !source.Venues.ContainsKey(Text(venue)) ||
            article.QuerySelectorAll("[aria-label='Event date']").Length != 1 ||
            article.QuerySelectorAll("[aria-label='Event time']").Length != 1 ||
            page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            canonical.GetAttribute("href") is not { Length: > 0 } url ||
            page.QuerySelectorAll("script[type='application/ld+json']") is not [var data] ||
            new[] { title, venue, article }.Any(x => x.Closest(hidden) != null) ||
            CalendarIndex.Restricted(page) || Attendance.UnavailableIn(main) || Attendance.AdultOnly(Attendance.WordsIn(main)))
            return new(items);
        var labels = page.QuerySelectorAll(group + "," + category + "," + access);
        var missing = labels.Length == 0 && items.Length == 0;
        if (!missing)
        {
            if (items.Length == 0 || labels.Length != 3 ||
                new[] { group, category, access }.Any(s => article.QuerySelectorAll(s).Length != 1) ||
                labels.Any(x => x.Closest(hidden) != null || x.QuerySelector(hidden) != null ||
                    x.QuerySelector("a,button,time,.price,.price-free") != null ||
                    x.ParentElement != labels[0].ParentElement)) return new(items);
            foreach (var label in labels) label.Remove();
        }
        var digest = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            url, schema = data.TextContent, body = BetweenElements().Replace(main.OuterHtml, "><")
        }));
        return new(items, Convert.ToHexString(digest), missing)
        {
            Unlabelled = missing ? TimetableOnly(source, page, article, title, venue, url) : []
        };
    }

    // A calendar may use a different directory for its canonical pages.
    // Require the same event slug and the complete schedule query, then
    // corroborate both timestamps against the visible selected session.
    private static AudienceCandidate[] TimetableOnly(Source source, IDocument page, IElement article,
        IElement title, IElement venue, string canonical)
    {
        const string hidden = "[hidden],[aria-hidden=true],template,del,s,strike";
        if (page.QuerySelector("base[href]") != null ||
            !Facts.PublicLink(canonical) || !Uri.TryCreate(canonical, UriKind.Absolute, out var address) ||
            address.Fragment.Length > 0 || address.IdnHost != source.Url.IdnHost ||
            address.Segments[^1] != source.Url.Segments[^1] || !CalendarIndex.SameSchedule(source.Url, address) ||
            article.QuerySelectorAll("[aria-label='Event date']") is not [var date] ||
            article.QuerySelectorAll("[aria-label='Event time']") is not [var times] ||
            new[] { date, times, title, venue }.Any(x => x.Closest(hidden) != null || x.QuerySelector(hidden) != null) ||
            SchemaAdapter.Scheduled(page).ToArray() is not [var schema] ||
            schema.Data["eventStatus"] == null || schema.Data["eventAttendanceMode"] == null ||
            schema.Data["typicalAgeRange"] != null ||
            SchemaAdapter.Events(source, [schema], false).ToArray() is not [var item] ||
            item.Title != Text(title) || item.Venue != Text(venue) || item.MinAge != 0 || item.MaxAge != 120 ||
            !source.AcceptsLocation(item.Venue, item.Latitude, item.Longitude) ||
            item.Url != source.Url.AbsoluteUri || CalendarIndex.SessionStart(source.Url, source.Zone) != item.Start ||
            !ShowsSchedule(source, date, times, item.Start, item.End)) return [];

        var schedules = page.QuerySelectorAll(".recurring-events-schedule");
        if (schedules.Length == 0) return [new(item)];
        if (schedules is not [var schedule] || !article.Contains(schedule)) return [];
        var sessions = RecurringSessions(source, page, item.Title, item.Venue, false, confirmStart: true).ToArray();
        if (sessions.Where(s => s.Start == item.Start).ToArray() is not [var selected] ||
            selected.End != item.End || selected.Url != item.Url) return [];
        return sessions.GroupBy(s => s.Start).Where(g => g.Count() == 1)
            .Select(g => new AudienceCandidate(g.Single())).ToArray();
    }
}
