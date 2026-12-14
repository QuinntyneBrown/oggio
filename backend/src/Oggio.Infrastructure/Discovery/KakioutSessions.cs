using System.Text.Json;
using System.Text.RegularExpressions;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class KakioutCalendar
{
    private static IEnumerable<Listing> Occurrences(Source source, JsonElement row, string title,
        string venue, Uri url, DateTimeOffset first, DateTimeOffset last, double? lat, double? lon)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(source.Zone);
        if (zone.GetUtcOffset(first) != first.Offset || zone.GetUtcOffset(last) != last.Offset ||
            last - first > TimeSpan.FromDays(120)) yield break;
        var flags = Information(row);
        if (flags == null || flags.Any(pair => Attendance.AgeLimited(pair.Value) ||
            (pair.Label is "Tickets" or "Admission" or "Booking" && Attendance.Unavailable(pair.Value)))) yield break;
        var name = PublishedTitle(row, title, first.Year, last.Year);
        var price = Free(row, flags) ? 0m : (decimal?)null;
        Listing? At(DateTimeOffset start, DateTimeOffset end, string category) =>
            Facts.Make(source, name, venue, url.AbsoluteUri, start, end, lat, lon, price) is { } listing
                ? listing with
                {
                    Category = category, Provider = "Kakiout",
                    Audience = "Family listing · check age limits and availability"
                }
                : null;
        if (first.Date == last.Date)
        {
            // A day can be the envelope for a number of shorter performances.
            if (Number(row, "duration_minutes") is > 0 and <= 720 &&
                last - first == TimeSpan.FromMinutes(Number(row, "duration_minutes")) &&
                At(first, last, "Family") is { } session) yield return session;
            yield break;
        }

        // An event spanning several dates is never evidence of recurrence
        // by itself. A daily time range must agree with both endpoints.
        if (!Is(row, "duration_minutes", JsonValueKind.Null) ||
            Exceptions().IsMatch(English(row, "summary")!) || flags.Any(pair =>
                Exceptions().IsMatch(pair.Value) || pair.Label is "Closures" or "Exceptions")) yield break;
        var windows = flags.Where(pair => Daily().IsMatch(pair.Value)).ToArray();
        if (windows is not [var window] || Attendance.Unavailable(window.Value) ||
            !DescribesProgramme(window.Label, name) || Ancillary().IsMatch(window.Value) ||
            flags.Any(pair => pair != window && ScheduleLabel().IsMatch(pair.Label)) ||
            WorkshopHours.Hours(window.Value) is not { } hours ||
            hours.Open.ToTimeSpan() != first.TimeOfDay || hours.Close.ToTimeSpan() != last.TimeOfDay) yield break;
        var day = DateOnly.FromDateTime(first.Date);
        var count = DateOnly.FromDateTime(last.Date).DayNumber - day.DayNumber + 1;
        for (var i = 0; i < count; i++)
        {
            var date = day.AddDays(i);
            DateTimeOffset? Clock(TimeOnly at) =>
                Facts.ParseDate(FormattableString.Invariant($"{date:yyyy-MM-dd}T{at:HH:mm}"), source.Zone);
            if (Clock(hours.Open) is { } start && Clock(hours.Close) is { } end &&
                start >= first && end <= last && At(start, end, "Family · daily hours") is { } session)
                yield return session;
        }
    }

    private static bool DescribesProgramme(string label, string name)
    {
        if (ProgrammeHours().IsMatch(label)) return true;
        var subject = Subject().Match(label);
        if (!subject.Success) return false;
        var topic = subject.Groups["topic"].Value.TrimEnd('s', 'S');
        return Word().Matches(name).Any(word =>
            word.Value.TrimEnd('s', 'S').Equals(topic, StringComparison.OrdinalIgnoreCase));
    }

    // Drop only matching year annotations when the feed also provides
    // the shorter name verbatim as the heading of a public reference.
    private static string PublishedTitle(JsonElement row, string title, int first, int last)
    {
        if (!Is(row, "references", JsonValueKind.Array)) return title;
        foreach (var link in row.GetProperty("references").EnumerateArray().Take(20))
        {
            if (link.Field("title") is not { Length: > 3 } name || !Facts.PublicLink(link.Field("url")) ||
                string.IsNullOrWhiteSpace(link.Field("publisher"))) continue;
            var seasons = first == last ? first.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : FormattableString.Invariant($"{first}-{last}");
            if (title == name + " " + seasons || title == name + " " + seasons.Replace('-', '–')) return name;
        }
        return title;
    }

    private static (string Label, string Value)[]? Information(JsonElement row)
    {
        if (Is(row, "practical_info", JsonValueKind.Null)) return [];
        if (!row.TryGetProperty("practical_info", out var facts) || !Is(facts, "en", JsonValueKind.Array) ||
            facts.GetProperty("en").GetArrayLength() > 32) return null;
        var result = new List<(string, string)>();
        foreach (var pair in facts.GetProperty("en").EnumerateArray())
        {
            if (pair.Field("label") is not { Length: > 0 and <= 160 } label ||
                pair.Field("value") is not { Length: > 0 and <= 2048 } value) return null;
            result.Add((label, value));
        }
        return [.. result];
    }

    private static bool Free(JsonElement row, (string Label, string Value)[] details)
    {
        if (!row.TryGetProperty("price", out var price) || !Is(price, "is_free", JsonValueKind.True) ||
            !Is(price, "tiers", JsonValueKind.Null) || price.Field("label") != "Free" ||
            price.Field("currency") != "CAD") return false;
        return (Is(price, "min", JsonValueKind.Null) || Number(price, "min") == 0) &&
            (Is(price, "max", JsonValueKind.Null) || Number(price, "max") == 0) &&
            details.Where(pair => pair.Label.Equals("Admission", StringComparison.OrdinalIgnoreCase))
                .All(pair => pair.Value.TrimEnd('.').Equals("Free", StringComparison.OrdinalIgnoreCase));
    }

    [GeneratedRegex(@"\bdaily(?: from)? \d{1,2}(?::\d\d)?\s*(?:[ap]\.?m\.?)?\s*(?:to|[-–—])\s*\d{1,2}(?::\d\d)?\s*[ap]\.?m\.?\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Daily();

    [GeneratedRegex(@"\b(?:except\w*|select(?:ed)? (?:days|dates)|closed (?:on|for the|every)|not (?:open|available|daily)|never|closures?|weekends? only)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Exceptions();

    [GeneratedRegex(@"\A(?:hours(?: of operation)?|opening hours|schedule|performance times)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ProgrammeHours();

    [GeneratedRegex(@"\A(?<topic>\p{L}{4,}) (?:installations?|performances?|exhibits?|displays?)\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Subject();

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();

    [GeneratedRegex(@"\b(?:parking|shuttles?|café|cafe|rentals?|tickets?|box office|not|normally|usually|approximately)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Ancillary();

    [GeneratedRegex(@"\b(?:dates|times|hours|schedule|closures)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ScheduleLabel();
}
