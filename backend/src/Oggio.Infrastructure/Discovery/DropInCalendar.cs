using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// Read visible, dated session groups. No scripts, calendar downloads or
// requests to booking systems. Venue consent and coordinates come from Source.
public sealed partial class DropInCalendar : ILocationCalendar
{
    public string Format => "local-drop-in";
    public IEnumerable<Listing> Parse(Source source, string content) => Read(source, content).Listings;

    public (IEnumerable<Listing> Listings, DateTimeOffset? GeneratedAt) Read(Source source, string content) =>
        Read(source, content, null);

    public (IEnumerable<Listing> Listings, DateTimeOffset? GeneratedAt) Read(Source source, string content,
        LocationDirectory? locations)
    {
        if (!content.Contains("</html>", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Incomplete drop-in schedule.");
        using var page = new HtmlParser().ParseDocument(content);
        if (page.QuerySelectorAll(".trust b") is not [var published] || !Visible(published))
            throw new InvalidDataException("Missing or ambiguous schedule date.");
        var stamp = Text(published);
        const string label = "Last checked: ";
        if (CalendarIndex.Restricted(page) || !stamp.StartsWith(label, StringComparison.Ordinal) ||
            !DateOnly.TryParseExact(stamp[label.Length..], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var checkedDay) ||
            Facts.ParseDate(stamp[label.Length..] + "T00:00", source.Zone) is not { } generated)
            throw new InvalidDataException("Restricted or undated drop-in schedule.");

        var heading = Text(page.QuerySelector("h1"));
        var directory = DirectoryLinks(source, page);
        var sections = page.QuerySelectorAll("section.day[id^='d-']");
        if (sections.Length == 0) throw new InvalidDataException("Missing drop-in dates.");
        var items = new List<Listing>();
        foreach (var group in sections.GroupBy(s => s.Id))
        {
            if (group.Take(2).ToArray() is not [var section]) continue;
            var date = section.Id![2..];
            if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ||
                day.DayNumber - checkedDay.DayNumber is < 0 or > 30 || !Agrees(section, day)) continue;
            foreach (var row in section.QuerySelectorAll("li.session"))
                if (row.Closest("section.day") == section &&
                    Session(source, row, heading, date, directory, locations) is { } session) items.Add(session);
        }
        return (items, generated);
    }

    private static bool Visible(IElement element) =>
        element.Closest("[hidden],[aria-hidden=true],template") == null &&
        element.QuerySelector("[hidden],[aria-hidden=true],template") == null;

    // A regenerated day ID must not move last week's visible timetable.
    private static bool Agrees(IElement section, DateOnly day)
    {
        var headings = section.QuerySelectorAll("h3");
        if (headings.Length == 0) return true;
        if (headings is not [var label] || !Visible(label)) return false;
        var expected = day.ToString("dddd, MMMM d", CultureInfo.InvariantCulture);
        if (label.Children.Length == 0) return Text(label) == expected;
        if (label.Children is not [var badge] || !badge.ClassList.Contains("badge")) return false;
        var marker = Text(badge);
        return (marker is "Today" or "Tomorrow" ||
            marker == "Weekend" && day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) &&
            Text(label) == expected + " " + marker;
    }

    private static bool Matches(IElement address, string street) =>
        Visible(address) && Text(address).Split(',')[0].Trim().Equals(street, StringComparison.OrdinalIgnoreCase);

    // A programme can move without changing its name. Check either the
    // venue page itself or a matching directory entry and local link.
    private static Dictionary<string, Uri> DirectoryLinks(Source source, IDocument page)
    {
        var verified = new Dictionary<string, Uri>(StringComparer.Ordinal);
        if (source.Venues.Values.All(v => v.Street == null)) return verified;
        var cards = page.QuerySelectorAll("a.place");
        if (cards.Length == 0)
        {
            var addresses = page.QuerySelectorAll(".visit-a");
            if (source.Venues.Count != 1 || addresses.Length == 0)
                throw new InvalidDataException("Missing venue directory or address.");
            if (page.QuerySelectorAll("h1") is [var heading] && Visible(heading) &&
                source.Venues.TryGetValue(Text(heading), out var location) && location.Street != null &&
                addresses is [var visit] && Matches(visit, location.Street))
                verified.Add(Text(heading), source.Url);
            return verified;
        }
        foreach (var group in cards.GroupBy(a => Text(a.QuerySelector(".place-t"))))
        {
            if (!source.Venues.TryGetValue(group.Key, out var venue) || venue.Street == null ||
                group.Take(2).ToArray() is not [var card] || card.QuerySelectorAll(".place-t").Length != 1 ||
                card.QuerySelectorAll(".place-a") is not [var address] ||
                !Matches(address, venue.Street) ||
                DirectoryUrl(source, card) is not { } url) continue;
            verified.Add(group.Key, url);
        }
        return verified;
    }

    private static Uri? DirectoryUrl(Source source, IElement? node)
    {
        if (node?.GetAttribute("href") is not { Length: > 1 and <= 512 } href ||
            !Uri.TryCreate(source.Url, href, out var url) || url.Scheme != Uri.UriSchemeHttps ||
            url.IdnHost != source.Url.IdnHost || !url.IsDefaultPort || url.UserInfo.Length > 0 ||
            url.Query.Length > 0 || url.Fragment.Length > 0 || url.AbsolutePath is "/" || url == source.Url) return null;
        return url;
    }

    private static Listing? Session(Source source, IElement row, string heading, string date,
        Dictionary<string, Uri> directory, LocationDirectory? locations)
    {
        if (row.QuerySelectorAll(".s-title") is not [var titleNode] || !Visible(titleNode) ||
            row.QuerySelectorAll(".s-meta") is not [var meta] || !Visible(meta) ||
            row.QuerySelectorAll("a.s-go") is not [var go] || go.Closest("[hidden],[aria-hidden=true],template") != null ||
            !Facts.PublicLink(go.GetAttribute("href")) ||
            Attendance.UnavailableIn(row)) return null;
        var title = string.Concat(titleNode.ChildNodes.OfType<IText>().Select(n => n.Data)).Trim();
        var tag = Text(titleNode.QuerySelector(".tag"));
        var place = meta.QuerySelector(".venue");
        var venue = place == null ? heading : Text(place);
        if (!source.Venues.TryGetValue(venue, out var location) || Attendance.Unavailable(title) ||
            Attendance.AdultOnly(title)) return null;
        if (location.Street != null)
        {
            if (!directory.TryGetValue(venue, out var expected)) return null;
            if (place == null ? expected != source.Url :
                meta.QuerySelectorAll(".venue").Length != 1 || DirectoryUrl(source, place) != expected) return null;
        }
        var fields = Text(meta).Split('·', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(value => value != venue).ToArray();
        var booking = Booking(source, go.GetAttribute("href")!, title);
        var policy = booking == null ? null : Policy(source, row, title, tag, venue);
        var band = Band(tag, fields);
        if (source.Programmes?.Any(p => p.Audience == "All ages") == true)
        {
            if (policy?.Audience == "All ages")
            {
                if (band == null || policy.Activity == null || Category(row) == null ||
                    titleNode.Children is not [var badge] || badge.Children.Length > 0) return null;
                var label = policy.MaxAge < 120 ? $"Ages {policy.MinAge} to {policy.MaxAge}" :
                    policy.MinAge == 0 ? tag : $"Ages {policy.MinAge} and up";
                band = new(policy.MinAge, policy.MaxAge, label);
            }
            else if (RequiresGuidance(source.Programmes, row, tag, title, venue)) return null;
        }
        if (band == null && policy is { RequireSessionAges: false } && fields.All(f => f == "Free"))
            band = new(policy.MinAge, policy.MaxAge, tag);
        if (band is not { } audience || policy != null &&
            (audience.Low < policy.MinAge || audience.High > policy.MaxAge)) return null;
        if (tag == "All ages" && Attendance.AgeLimited(title) ||
            audience.High > 1 && Infant().IsMatch(title) && !Toddler().IsMatch(title) ||
            audience.High > 3 && Toddler().IsMatch(title)) return null;
        if (row.QuerySelectorAll(".s-time") is not [var interval] || !Visible(interval)) return null;
        var times = interval.QuerySelectorAll("bdi");
        if (times.Length != 2) return null;
        DateTimeOffset? At(IElement element) =>
            TimeOnly.TryParseExact(Text(element), "h:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
                ? Facts.ParseDate(date + "T" + t.ToString("HH:mm", CultureInfo.InvariantCulture), source.Zone) : null;

        var link = booking ?? source.Url.AbsoluteUri + "#d-" + date;
        var listing = Facts.Make(source, title, venue, link, At(times[0]), At(times[1]),
            price: fields.Contains("Free") || policy?.Free == true ? 0 : null, min: audience.Low, max: audience.High);
        return listing == null ? null : listing with
        {
            Provider = source.Url.Host, Audience = audience.Label, ChildRequired = tag != "All ages",
            Tags = policy?.DropInTopic is { } topic && Category(row) == "cat-" + policy.Category &&
                titleNode.Children is [var onlyTag] && onlyTag.Children.Length == 0 &&
                string.Join(' ', Words(title)).Equals(tag + " Drop In", StringComparison.OrdinalIgnoreCase)
                ? [topic] : [],
            BirthToMonths = audience.BirthToMonths,
            Facility = Facility(source, locations, policy, row, venue),
            Supervision = row.ClassList.Contains("cat-swim") ? source.PoolSupervision : null,
            Category = row.ClassList.Contains("cat-library") ? "Library"
                : tag == "Family" && audience.High <= 6 && row.ClassList.Contains("cat-early_years") &&
                    !NonActivity().IsMatch(title) ? "Early years play" : "Drop-in"
        };
    }

    [GeneratedRegex(@"\b(?:infants?|baby|babies)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Infant();
    [GeneratedRegex(@"\btoddlers?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Toddler();
    [GeneratedRegex(@"\b(?:special event|intake|screening|registration|support group|assessment|clinic|appointments?|consultation)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NonActivity();

    // Display the publisher's registration link only when its origin, tenant,
    // human-readable slug and numeric activity id agree. Never request it.
    private static string? Booking(Source source, string link, string title)
    {
        if (source.BookingPath is not { } root ||
            !Uri.TryCreate(link, UriKind.Absolute, out var uri) || !root.IsBaseOf(uri) ||
            uri.Query.Length > 0 || uri.Fragment.Length > 0 || uri.UserInfo.Length > 0 ||
            !uri.AbsoluteUri.StartsWith(root.AbsoluteUri, StringComparison.Ordinal)) return null;
        var slug = string.Join('-', Words(title)).ToLowerInvariant();
        if (uri.AbsoluteUri[root.AbsoluteUri.Length..].Split('/') is not [var key, { Length: > 0 and <= 18 } id] ||
            key.Length == 0 || key != slug || !id.All(char.IsAsciiDigit)) return null;
        return uri.AbsoluteUri;
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex Breaks();
    private static string[] Words(string title) => Breaks().Split(title).Where(s => s.Length > 0).ToArray();

    [GeneratedRegex(@"\b(?:only|seniors?|adults?|youths? only|teens?|tweens?|invitation|advanced|competitive|adapted|girls?|boys?|ages?|years?|months?)\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Restricted();

    // The full title, including its language, must already agree with the
    // booking link. Only remove a recognised language for the policy lookup.
    // The displayed title and the link keep the publisher's exact wording.
    private static readonly Lazy<HashSet<string>> Languages = new(() =>
        CultureInfo.GetCultures(CultureTypes.NeutralCultures).Where(c => c.Name.Length != 0)
            .Select(c => c.EnglishName).ToHashSet(StringComparer.OrdinalIgnoreCase));

    // Open attendance on a directory can still have an operator's minimum
    // age. A broken booking link, another audience label or a new category
    // must not widen a reviewed class to every child.
    private static bool RequiresGuidance(ProgrammePolicy[] rules, IElement row, string tag, string title, string venue)
    {
        var name = ProgrammeName(title);
        foreach (var p in rules)
        {
            if (p.Audience != "All ages" || p.Venue != null && p.Venue != venue) continue;
            var activity = $"{p.Qualifier} {p.Activity}";
            if (name.Equals(activity, StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith(activity + " ", StringComparison.OrdinalIgnoreCase)) return true;
            if (p.Venue == null && tag == "All ages" && (Category(row) is not { } category ||
                category.Equals("cat-" + p.Category, StringComparison.OrdinalIgnoreCase))) return true;
        }
        return false;
    }

    private static string? Category(IElement row) =>
        row.ClassList.Where(c => c.StartsWith("cat-", StringComparison.Ordinal)).ToArray() is [var one] ? one : null;

    private static string ProgrammeName(string title)
    {
        var name = string.Join(' ', Words(title));
        return name.StartsWith("Drop In ", StringComparison.OrdinalIgnoreCase) ? name[8..] : name;
    }

    private static ProgrammePolicy? Policy(Source source, IElement row, string title, string tag, string venue)
    {
        if (source.Programmes == null || tag is not ("Family" or "Kids" or "All ages") || Restricted().IsMatch(title)) return null;
        const string prefix = "Multilingual ";
        if (title.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            if (tag != "Family" || !row.ClassList.Contains("cat-library") ||
                title[prefix.Length..].Split(": ") is not [var subject, var language] ||
                !Languages.Value.Contains(language)) return null;
            title = subject;
        }
        if (!title.All(c => char.IsLetter(c) || c is ' ' or '-' or '&')) return null;
        var name = ProgrammeName(title);
        ProgrammePolicy? match = null;
        foreach (var rule in source.Programmes)
        {
            if (rule.Audience != tag || rule.Venue != null && rule.Venue != venue ||
                rule.Qualifier == null || !row.ClassList.Contains("cat-" + rule.Category) ||
                !name.StartsWith(rule.Qualifier + " ", StringComparison.OrdinalIgnoreCase)) continue;
            var activity = name[(rule.Qualifier.Length + 1)..];
            if (rule.Activity != null && !activity.Equals(rule.Activity, StringComparison.OrdinalIgnoreCase)) continue;
            if (match != null) return null;
            match = rule;
        }
        return match;
    }

    private static string Text(IElement? node) =>
        string.Join(' ', (node?.TextContent ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    [GeneratedRegex(@"\A(?:Ages (?<low>\d{1,2}) to (?<high>\d{1,2})|" +
        @"(?:Birth|(?<months>\d{1,2}) months) to (?<high>\d{1,2}) (?<unit>months|years)|" +
        @"(?<months>\d{1,2}) to (?<high>\d{1,2}) (?<unit>months))\z")]
    private static partial Regex Ages();

    private readonly record struct AudienceBand(int Low, int High, string Label, int? BirthToMonths = null);

    private static AudienceBand? Band(string tag, string[] fields)
    {
        var detail = fields.Where(v => v != "Free").ToArray();
        if (detail.Length == 0 && tag == "All ages") return new(0, 120, tag);
        if (tag is not ("Family" or "Kids") || detail.Length != 1) return null;
        var match = Ages().Match(detail[0]);
        if (!match.Success) return null;
        int Number(string field) => match.Groups[field].Success
            ? int.Parse(match.Groups[field].Value, CultureInfo.InvariantCulture) : 0;
        // Include only full age years when the family supplies ages in years.
        var low = Math.Max(Number("low"), (Number("months") + 11) / 12);
        var inMonths = match.Groups["unit"].Value == "months";
        var high = inMonths ? Number("high") / 12 - 1 : Number("high");
        return low <= high && high <= 17
            ? new(low, high, detail[0], inMonths && low == 0 ? Number("high") : null) : null;
    }
}
