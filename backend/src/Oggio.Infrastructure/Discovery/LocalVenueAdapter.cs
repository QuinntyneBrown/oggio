using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Personal local calendars only. An adult listing never establishes eligibility for a child.
public sealed partial class LocalVenueAdapter(Catalog? catalog = null) : ISeriesCalendar, IProgrammeGuide, ICombinedCalendar
{
    private readonly InterestMatcher? activities = catalog == null ? null :
        new(catalog.ActivityKeywords.Keys, catalog.ActivityKeywords, includeName: false);
    public string Format => "local-venue";
    private static string Text(IElement? element) =>
        string.Join(' ', (element?.TextContent ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        if (!content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Truncated venue calendar.");
        using var page = new HtmlParser().ParseDocument(content);
        if (SchemaAdapter.NoIndex(page)) return [];
        if (source.SinglePage) return EventTypeGames(source, page, catalog?.SearchKeywords.Keys.AsEnumerable() ?? []);
        var events = source.AccompaniedTeamGames != null ? Arena(source, page) : source.Url.Host switch
        {
            "www.destinationtoronto.com" => Direct(source, Entries(source, page)),
            "tonightlife.co" => Headliners(source, page),
            "tourismhamilton.com" => Hamilton(source, page),
            _ => throw new InvalidDataException("Unknown venue calendar.")
        };
        return events.ToArray();
    }

    private static DateTimeOffset? Local(Source source, string value, string format) =>
        DateTime.TryParseExact(value, format, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var time)
            ? Facts.ParseDate(time.ToString("s", CultureInfo.InvariantCulture), source.Zone) : null;

    private static Listing? Session(Source source, string title, string venue, string? path, DateTimeOffset? start,
        string provider, string category, int min = 18, DateTimeOffset? end = null, double? lat = null, double? lon = null)
    {
        if (start == null || Attendance.Unavailable(title) ||
            (lat.HasValue && lon.HasValue ? !source.AcceptsLocation(venue, lat.Value, lon.Value) : !source.Venues.ContainsKey(venue)) ||
            !Uri.TryCreate(source.Url, path, out var url) || url.Host != source.Url.Host) return null;
        var listing = Facts.Make(source, title, venue, url.AbsoluteUri, start,
            end ?? Facts.NextMidnight(start.Value, source.Zone), lat, lon, min: min, unknownEnd: end == null);
        return listing == null ? null : listing with
        {
            Provider = provider, Category = category, Audience = min == 0 ? "All ages" :
                min > 18 ? $"Ages {min}+" : "Check age limits"
        };
    }

    private static IEnumerable<Listing> Arena(Source source, IDocument page)
    {
        var venue = source.Venues.Keys.Single();
        var cards = page.QuerySelectorAll(".eventItem");
        if (cards.Length == 0) throw new InvalidDataException("Missing arena schedule.");
        foreach (var card in cards)
        {
            var link = card.QuerySelector("h3.title a");
            var name = Text(link);
            var date = Text(card.QuerySelector(".m-date__singleDate")).Replace(" / ", " ");
            var time = Text(card.QuerySelector(".time .start"));
            var evidence = Attendance.WordsIn(card);
            if (link?.GetAttribute("href") is not { Length: > 0 } path ||
                !Uri.TryCreate(source.Url, path, out var detail) || detail.AbsolutePath == source.Url.AbsolutePath ||
                detail.Fragment.Length > 0 || Attendance.Unavailable(evidence) || card.QuerySelector("a.tickets.onsalenow") == null ||
                !name.Contains(" vs ", StringComparison.OrdinalIgnoreCase)) continue;
            var start = Local(source, $"{date} {time}", "dddd MMM d, yyyy h:mm tt");
            // The arena's child ticket policy applies to regular team games.
            // A matchup title alone is insufficient for a family recommendation.
            var supervised = card.ClassList.Contains("team") && !Attendance.AgeLimited(evidence);
            if (Session(source, name, venue, path, start,
                venue, "Live sports", supervised ? 0 : Attendance.AdultMinimum(evidence)) is { } game)
                yield return supervised ? game with { Audience = "Children with an adult · check ticket requirements" } : game;
        }
    }

    private static IEnumerable<Listing> Hamilton(Source source, IDocument page)
    {
        var title = Text(page.QuerySelector("h1.banner__title-content"));
        var venue = Text(page.QuerySelector("a[href^='/partner/']"));
        var date = page.QuerySelector("h2.info__date") ?? throw new InvalidDataException("Missing Hamilton date.");
        var text = string.Join(" ", date.ChildNodes.Select(n => n.TextContent.Trim())).Replace(".", "");
        var category = page.QuerySelector("a[href='/events-calendar/category/sports']") != null ? "Live sports" :
            page.QuerySelector("a[href='/events-calendar/category/music']") != null ? "Arena concert" : null;
        if (category == null) yield break;
        var start = Local(source, text, "MMMM d, yyyy h:mm tt");
        if (Session(source, title, venue, source.Url.AbsoluteUri, start, "Tourism Hamilton", category) is { } show)
            yield return show;
    }

    private static IEnumerable<Listing> Headliners(Source source, IDocument page)
    {
        var sections = page.QuerySelectorAll("section[aria-labelledby^='d-']");
        if (sections.Length == 0) throw new InvalidDataException("Missing nightlife calendar.");
        foreach (var section in sections)
        {
            var date = section.GetAttribute("aria-labelledby")![2..];
            foreach (var card in section.QuerySelectorAll("article"))
            {
                if (!card.QuerySelectorAll("span").Any(span => Text(span) == "Headliner") ||
                    Attendance.Unavailable(Text(card))) continue;
                var link = card.QuerySelector("h3 a");
                var path = link?.GetAttribute("href");
                if (path == null || !path.StartsWith("/events/", StringComparison.Ordinal) ||
                    !path.EndsWith("-" + date, StringComparison.Ordinal)) continue;
                var venue = Text(card.QuerySelector("h3 + p span"));
                var clock = Text(link?.ParentElement?.PreviousElementSibling).Replace(".", "");
                var value = $"{date} {clock}";
                var start = Local(source, value, "yyyy-MM-dd h tt") ?? Local(source, value, "yyyy-MM-dd h:mm tt");
                if (Session(source, Text(link), venue, path, start, "Tonightlife", "Live music headliner", 19) is { } show)
                    yield return show;
            }
        }
    }
}
