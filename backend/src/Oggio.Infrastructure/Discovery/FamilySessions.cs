using System.Globalization;
using System.Text.RegularExpressions;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalVenueAdapter
{
    private const RegexOptions FamilyText = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

    [GeneratedRegex(@"\b(?:arena|stadium|ballpark|coliseum|velodrome)\b", FamilyText)]
    private static partial Regex SportsVenue();

    [GeneratedRegex(@"\bguided (?:venue |stadium |arena )?tours?\b", FamilyText)]
    private static partial Regex GuidedTour();

    [GeneratedRegex(@"\b(?:all[ -]ages|family[ -]friendly|for (?:the )?(?:whole|entire) family|families (?:are )?(?:invited|welcome))\b", FamilyText)]
    private static partial Regex FamilyInvitation();

    [GeneratedRegex(@"\b(?:not|no (?:kids|children|minors|families)|only for|adults? only|except|excluding|exclusively|restricted|" +
        @"must be|years? (?:old|or|and)|older|younger|(?<!all[ -])age[sd]?|grades?|limited to|doors (?:at|open))\b", FamilyText)]
    private static partial Regex Limits();

    [GeneratedRegex(@"\b(?:seatings?|showtimes?|sessions?|performances|time slots?|noon|midnight)\b|" +
        @"\b\d{1,2}(?::\d{2}|\s*[ap]\.?m\b)", FamilyText)]
    private static partial Regex ExtraTimes();

    [GeneratedRegex(@"\b(?:two|2) (?:seatings|showtimes|sessions|performances|time slots)(?: each day| daily)?" +
        @"(?: from | at |: )(?<first>[^!?;\n]{4,40}?) and (?<second>[^!?;\n]{4,40})\z", FamilyText)]
    private static partial Regex TwoTimes();

    [GeneratedRegex(@"\$|\b(?:tickets?|donations?|admission|fees?|payments?|purchase|discount|members?|paid|costs?|charge|CAD|USD)\b", FamilyText)]
    private static partial Regex CostTerms();

    private IEnumerable<Listing> FamilySessions(Source source, Entry entry)
    {
        if (entry.End is not { } end || end - entry.Start > TimeSpan.FromHours(8) ||
            end - entry.Start < TimeSpan.FromMinutes(15) || entry.Description.Length > 4096) yield break;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(source.Zone);
        var local = TimeZoneInfo.ConvertTime(entry.Start, zone);
        if (local.Date != TimeZoneInfo.ConvertTime(end, zone).Date) yield break;
        var description = string.Join(' ', entry.Description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var text = entry.Title + " " + description;
        if (Attendance.AgeLimited(text) || Limits().IsMatch(text)) yield break;
        var dates = new List<(DateTimeOffset Start, DateTimeOffset End)> { (entry.Start, end) };
        // Only an explicit pair on the dated card can supply another slot.
        // Require both intervals and corroborate the first one to the minute.
        if (ExtraTimes().IsMatch(text))
        {
            var pair = TwoTimes().Match(text);
            if (!pair.Success || ExtraTimes().IsMatch(text[..pair.Index]) ||
                WorkshopHours.Hours(pair.Groups["first"].Value, true) is not { } a ||
                WorkshopHours.Hours(pair.Groups["second"].Value, true) is not { } b ||
                b.Open < a.Close || b.Close - b.Open > TimeSpan.FromHours(8) ||
                b.Close - b.Open < TimeSpan.FromMinutes(15)) yield break;
            DateTimeOffset? At(TimeOnly time) => Facts.ParseDate(
                (local.Date + time.ToTimeSpan()).ToString("s", CultureInfo.InvariantCulture), source.Zone);
            if (At(a.Open) != entry.Start || At(a.Close) != end ||
                At(b.Open) is not { } start2 || At(b.Close) is not { } end2 || start2 < end || end2 <= start2) yield break;
            dates.Add((start2, end2));
        }
        else if (end - entry.Start == TimeSpan.FromHours(1)) yield break;

        // An unmapped library card could otherwise displace the authoritative
        // record under the same (name, time, venue) key before reconciliation.
        var library = entry.Venue.Contains("Library", StringComparison.OrdinalIgnoreCase);
        if (library && !LibraryAdapter.IsBranch(entry.Venue)) yield break;
        var category = library ? LibraryAdapter.Notice :
            entry.Has("live-music") ? "Live music" : entry.Has("theatre-opera") ? "Theatre" : "Family";
        var tags = activities?.InFields(entry.Description.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)) ?? [];
        foreach (var date in dates)
            if (Session(source, entry.Title, entry.Venue, entry.Url.AbsoluteUri, date.Start, "Destination Toronto",
                category, 0, date.End, entry.Latitude, entry.Longitude) is { } item)
                yield return item with
                {
                    Price = entry.Free && !CostTerms().IsMatch(text) ? 0 : null,
                    Audience = "Family programme · confirm ages and availability",
                    // Keep the exact notice marker for branch reconciliation. Only
                    // recognised activities can become persistent search labels.
                    Category = library ? category : string.Join(", ", tags.Prepend(category)),
                    Tags = [.. entry.Tags, .. tags]
                };
    }
}
