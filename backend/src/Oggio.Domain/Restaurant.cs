using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Oggio.Domain;

/// <summary>L2-373: one period a restaurant is open. A close at or before the open means it closes after midnight.</summary>
public sealed record OpeningPeriod(int Weekday, string Opens, string Closes);

/// <summary>What the Oggio team can say about a restaurant (L2-373 criterion 1).</summary>
public sealed record RestaurantDetails(
    string? Name, string? Slug, string? Cuisine, string? Summary, string? Description, string? Address,
    double? Latitude, double? Longitude, string? Area, string? TimeZone, int? PriceRange, string? Website, string? Phone,
    string? BookingLink, string[]? FamilyDetails, string[]? DietaryOptions, OpeningPeriod[]? Hours);

public static partial class RestaurantRules
{
    public const string Draft = "draft", Published = "published", Closed = "closed";

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")] private static partial Regex SlugShape();
    [GeneratedRegex(@"^([01]\d|2[0-3]):[0-5]\d$")] private static partial Regex Clock();

    public static bool ValidSlug(string slug) => slug.Length <= 80 && SlugShape().IsMatch(slug);

    /// <summary>A link made from a name: lower case letters and digits, with single hyphens.</summary>
    public static string Slugify(string name)
    {
        var plain = new StringBuilder();
        foreach (var c in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            plain.Append(char.IsAsciiLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-');
        }
        var slug = Regex.Replace(plain.ToString(), "-+", "-").Trim('-');
        return slug.Length > 80 ? slug[..80].TrimEnd('-') : slug;
    }

    /// <summary>L2-374 criterion 3: one message for every problem. Nothing is saved while there is one.</summary>
    public static List<string> Problems(RestaurantDetails details)
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(details.Name)) problems.Add("Give the restaurant a name.");
        else if (details.Name.Length > 120) problems.Add("The name is longer than 120 characters.");
        if (!string.IsNullOrEmpty(details.Slug) && !ValidSlug(details.Slug))
            problems.Add("The link may use only lower case letters, digits and single hyphens.");
        if (details.PriceRange is < 1 or > 4) problems.Add("The price range runs from 1 ($) to 4 ($$$$).");
        foreach (var (label, link) in new[] { ("website", details.Website), ("booking link", details.BookingLink) })
            if (!string.IsNullOrWhiteSpace(link) && !(Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"))
                problems.Add($"The {label} must be an http or https address.");
        if (details.Latitude is < -90 or > 90) problems.Add("The latitude must be between -90 and 90.");
        if (details.Longitude is < -180 or > 180) problems.Add("The longitude must be between -180 and 180.");
        if (!string.IsNullOrWhiteSpace(details.TimeZone) && !ValidZone(details.TimeZone)) problems.Add("The time zone is not known.");
        problems.AddRange(HoursProblems(details.Hours ?? []));
        return problems;
    }

    private static bool ValidZone(string id)
    {
        try { TimeZoneInfo.FindSystemTimeZoneById(id); return true; }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException) { return false; }
    }

    private static IEnumerable<string> HoursProblems(OpeningPeriod[] hours)
    {
        var valid = new List<(int Day, int Start, int End)>();
        foreach (var period in hours)
        {
            if (period.Weekday is < 0 or > 6) { yield return $"Weekday {period.Weekday} is not between 0 (Sunday) and 6 (Saturday)."; continue; }
            if (!TryMinutes(period.Opens, out var start) || !TryMinutes(period.Closes, out var end))
            { yield return "Opening times are written as 24-hour HH:mm, such as 11:30."; continue; }
            if (start == end) { yield return $"A period on weekday {period.Weekday} opens and closes at {period.Opens}."; continue; }
            valid.Add((period.Weekday, start, end > start ? end : end + 1440));
        }
        for (var i = 0; i < valid.Count; i++)
            for (var j = i + 1; j < valid.Count; j++)
                if (valid[i].Day == valid[j].Day && valid[i].Start < valid[j].End && valid[j].Start < valid[i].End)
                    yield return $"Two periods on weekday {valid[i].Day} overlap.";
    }

    public static bool TryMinutes(string? clock, out int minutes)
    {
        minutes = 0;
        if (clock is null || !Clock().IsMatch(clock)) return false;
        minutes = int.Parse(clock[..2], CultureInfo.InvariantCulture) * 60 + int.Parse(clock[3..], CultureInfo.InvariantCulture);
        return true;
    }

    /// <summary>L2-374 criterion 4: what a draft still needs before it can be published.</summary>
    public static List<string> Missing(RestaurantDetails details)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(details.Name)) missing.Add("name");
        if (string.IsNullOrWhiteSpace(details.Cuisine)) missing.Add("cuisine");
        if (string.IsNullOrWhiteSpace(details.Summary)) missing.Add("summary");
        if (string.IsNullOrWhiteSpace(details.Address)) missing.Add("address");
        if (string.IsNullOrWhiteSpace(details.Area)) missing.Add("area");
        if (details.Hours is not { Length: > 0 }) missing.Add("hours");
        return missing;
    }
}

public static class OpeningHours
{
    /// <summary>L2-375 criterion 2: open at this local time, counting yesterday's period that runs past midnight.</summary>
    public static bool IsOpen(IEnumerable<OpeningPeriod> hours, DateTime local)
    {
        var day = (int)local.DayOfWeek;
        var minute = local.Hour * 60 + local.Minute;
        foreach (var period in hours)
        {
            if (!RestaurantRules.TryMinutes(period.Opens, out var start) || !RestaurantRules.TryMinutes(period.Closes, out var end)) continue;
            if (period.Weekday == day && minute >= start && (end > start ? minute < end : true)) return true;
            if (end <= start && period.Weekday == (day + 6) % 7 && minute < end) return true;
        }
        return false;
    }

    /// <summary>L2-385: what a card says besides open or closed: "until 15:00", "Opens today at 11:30", "Closed today" or nothing.</summary>
    public static string Note(IReadOnlyCollection<OpeningPeriod> hours, DateTime local)
    {
        var day = (int)local.DayOfWeek;
        var minute = local.Hour * 60 + local.Minute;
        var today = hours.Where(p => p.Weekday == day).ToArray();
        if (IsOpen(hours, local))
        {
            // The period that holds this minute, today or running past midnight from yesterday.
            foreach (var p in hours)
            {
                if (!RestaurantRules.TryMinutes(p.Opens, out var start) || !RestaurantRules.TryMinutes(p.Closes, out var end)) continue;
                var now = p.Weekday == day && minute >= start && (end <= start || minute < end);
                var carried = end <= start && p.Weekday == (day + 6) % 7 && minute < end;
                if (now || carried) return "until " + p.Closes;
            }
            return "";
        }
        if (today.Length == 0) return "Closed today";
        var next = today.Where(p => RestaurantRules.TryMinutes(p.Opens, out var s) && s > minute).OrderBy(p => p.Opens, StringComparer.Ordinal).FirstOrDefault();
        return next is null ? "Closed for today" : "Opens today at " + next.Opens;
    }

    /// <summary>L2-375 criterion 4: seven days, Sunday first, each with its periods in order.</summary>
    public static OpeningDay[] Week(IEnumerable<OpeningPeriod> hours) =>
        [.. Enumerable.Range(0, 7).Select(day => new OpeningDay(day,
            [.. hours.Where(x => x.Weekday == day).OrderBy(x => x.Opens, StringComparer.Ordinal)]))];
}

public sealed record OpeningDay(int Weekday, OpeningPeriod[] Periods);
