using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class RegistrationCalendar
{
    public IEnumerable<Listing> Sessions(Source detail, CalendarLink link, string content)
    {
        if (link is not Appointment entry || entry.Page != detail.Url)
            throw new InvalidDataException("Missing registration card.");
        using var page = CalendarIndex.Canonical(content, entry.Canonical);
        if (page.QuerySelectorAll("form[action]") is not [var form] ||
            !Uri.TryCreate(detail.Url, form.GetAttribute("action"), out var posted) || posted != detail.Url ||
            form.QuerySelectorAll("h2.panel-title") is not [var title] || WordsIn(title) != entry.Title ||
            form.QuerySelectorAll(".EventDisplay") is not [var body] ||
            body.QuerySelectorAll(".EventSummary") is not [var summary] ||
            body.QuerySelectorAll(".EventDetails [id$=WhenData]") is not [var when] ||
            body.QuerySelectorAll(".EventDetails [id$=AddressData]") is not [var where] ||
            !Times(when, entry.Date, detail.Zone, out var start, out var finish) ||
            Address(detail, WordsIn(where), page) is not { } location || UnavailableIn(body)) yield break;
        var description = WordsIn(summary);
        if (description.Length is < 1 or > 8192 || !InPerson(description, location) ||
            !Ages(entry.Title + " " + description, out var low, out var high)) yield break;

        var required = Required().IsMatch(description);
        DateTimeOffset? deadline = null;
        if (required && !Deadline(body, detail.Zone, start, out deadline)) yield break;
        // A short, registered class has a teaching slot. General bookings
        // may include a reception or building access beyond a performance.
        var guided = deadline != null && finish - start <= TimeSpan.FromHours(3) &&
            Workshop().IsMatch(entry.Title) && ArtInstructor().IsMatch(description) && Making().IsMatch(description) &&
            !OtherSchedule().IsMatch(entry.Title + " " + description);
        if (Facts.Make(detail, entry.Title, location, entry.Url.AbsoluteUri, start, finish,
            min: low, max: high, unknownEnd: !guided) is not { } listing) yield break;
        var topics = activities.InFields(description.Split('\n'));
        if (!topics.Contains("Crafts") && Workshop().IsMatch(entry.Title) &&
            (ArtProject().IsMatch(description) ||
             ArtInstructor().IsMatch(description) && Making().IsMatch(description)))
            topics = [.. topics, "Crafts"];
        yield return listing with
        {
            Audience = required ? "Family programme · registration required, check admission"
                : "Family programme · confirm registration and admission",
            RegisterBy = deadline, TicketQuote = WorkshopFee(description),
            ChildRequired = high < 18, Provider = listing.Venue,
            Category = string.Join(", ", topics.Prepend("Family")), Tags = topics
        };
    }

    private const RegexOptions Case = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    [GeneratedRegex(@"\b(?:workshop|class|studio|lab)\b", Case)]
    private static partial Regex Workshop();

    [GeneratedRegex(@"\b(?:art projects?|art[- ]making|hands[- ]on art|paper folding|printmaking)\b", Case)]
    private static partial Regex ArtProject();

    [GeneratedRegex(@"\b(?:arts? (?:educator|instructor|teacher|facilitator)|teaching artist)\b", Case)]
    private static partial Regex ArtInstructor();

    [GeneratedRegex(@"\b(?:(?:make|create|design|decorate) (?:your|their|a|an)|creations? per|take home your)\b", Case)]
    private static partial Regex Making();

    private static bool Times(IElement element, DateOnly date, string zone, out DateTimeOffset start,
        out DateTimeOffset end)
    {
        start = end = default;
        var match = Window().Match(WordsIn(element));
        if (!match.Success || !DateOnly.TryParseExact(match.Groups[1].Value, "M/d/yyyy", English,
                DateTimeStyles.None, out var day) || date != day) return false;
        var tz = TimeZoneInfo.FindSystemTimeZoneById(zone);
        DateTimeOffset? Clock(string text) => TimeOnly.TryParseExact(text, "h:mm tt", English,
            DateTimeStyles.None, out var time) ? Facts.ParseDate(day.ToDateTime(time).ToString("s", English), zone) : null;
        if (Clock(match.Groups[2].Value) is not { } from || Clock(match.Groups[3].Value) is not { } to ||
            to <= from || tz.GetUtcOffset(from) != tz.GetUtcOffset(to) ||
            match.Groups[4].Value != (tz.IsDaylightSavingTime(from) ? tz.DaylightName : tz.StandardName)) return false;
        start = from;
        end = to;
        return true;
    }

    private static bool Ages(string description, out int low, out int high)
    {
        low = 0;
        high = 120;
        var text = Amount().Replace(description, " ");
        var ages = Recommended().Match(text);
        if (!ages.Success) return Unrestricted(text);
        if (AgeLimited(text.Remove(ages.Index, ages.Length)) ||
            !int.TryParse(ages.Groups[1].Value, out low) || low > 17) return false;
        return !ages.Groups[2].Success ||
            int.TryParse(ages.Groups[2].Value, out high) && high >= low && high <= 17;
    }

    [GeneratedRegex(@"^(\d{1,2}/\d{1,2}/\d{4}) (\d{1,2}:\d{2} [AP]M) - (\d{1,2}:\d{2} [AP]M) ([A-Za-z ]+ Time)\z")]
    private static partial Regex Window();

    [GeneratedRegex(@"\$\d+(?:\.\d\d)?(?:\s*\+\s*(?:HST|GST|tax))?", RegexOptions.IgnoreCase)]
    private static partial Regex Amount();

    [GeneratedRegex(@"\bages? (\d{1,2})(?: *(?:-|–|to) *(\d{1,2})\b| and (?:up|older)\b|\+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Recommended();
}
