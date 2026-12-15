using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class TorontoAdapter : IPagedCalendar
{
    public string Format => "toronto-drop-in";

    // Partition on local dates so a change in the schedule between requests
    // cannot move an occurrence across an offset-based page boundary.
    private const int DaysPerRequest = 15;
    public Uri Page(Source source, DateOnly first, string? cursor)
    {
        var offset = cursor switch
        {
            null => 0,
            "second" => DaysPerRequest,
            _ => throw new InvalidDataException("Unexpected recreation window.")
        };
        return CityData.Dates(source.Url, "First Date", first.AddDays(offset), DaysPerRequest);
    }

    public string? NextCursor(string content, int page = 1) => page == 1 ? "second" : null;

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var document = JsonDocument.Parse(content);
        var activities = ReviewedActivities(source);
        foreach (var row in CityData.Records(document, "Location ID", "Course Title", "Age Min", "Age Max",
            "First Date", "Last Date", "DayOftheWeek", "Start Hour", "Start Minute", "End Hour", "End Min"))
        {
            var title = row.Field("Course Title");
            var id = row.Field("Location ID");
            if (title is null || id is null || !int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out _) ||
                !source.Venues.TryGetValue(id, out var place) || string.IsNullOrWhiteSpace(place.Name) ||
                Audience(source, row, title, activities.GetValueOrDefault(title)) is not { } audience) continue;

            var day = row.Field("First Date");
            if (day != row.Field("Last Date") ||
                !DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
                row.Field("DayOftheWeek") != date.DayOfWeek.ToString()) continue;

            DateTimeOffset? Time(string hours, string minutes)
            {
                if (!int.TryParse(row.Field(hours), out var hour) || hour is < 0 or > 23 ||
                    !int.TryParse(row.Field(minutes), out var minute) || minute is < 0 or > 59) return null;
                return Facts.ParseDate(FormattableString.Invariant($"{day}T{hour:00}:{minute:00}:00"), source.Zone);
            }
            var link = "https://www.toronto.ca/explore-enjoy/parks-recreation/places-spaces/parks-and-recreation-facilities/location/?id=" + id;
            // Admission only. The City publishes these fees separately from the CKAN schedule (see docs/sources.md).
            var free = place.FreeDropIns || title is "Figure Skating" or "Ice Breakdancing" ||
                FreeYouthSport(row, title, audience.Min, audience.Max) ||
                title.StartsWith("Leisure Swim", StringComparison.OrdinalIgnoreCase) ||
                title.StartsWith("Leisure Skate", StringComparison.OrdinalIgnoreCase) ||
                title.StartsWith("Shinny", StringComparison.OrdinalIgnoreCase);
            if (Facts.Make(source, title, id, link, Time("Start Hour", "Start Minute"), Time("End Hour", "End Min"),
                price: free ? 0 : null, min: audience.Min, max: audience.Max) is { } item)
                yield return item with
                {
                    Provider = "Toronto recreation",
                    Supervision = title.StartsWith("Leisure Swim", StringComparison.OrdinalIgnoreCase)
                        ? source.PoolSupervision : null,
                    Category = audience.Category,
                    Audience = audience.Label,
                    ChildRequired = audience.ChildRequired
                };
        }
    }

    // A family qualifier can follow the sport as a subtitle or phrase. Match
    // the entire label, so an adapted, adult or restricted variant cannot slip in.
    [GeneratedRegex(@"\A(?:Leisure Swim|Shinny|Basketball|Soccer|Badminton|Pickleball|Table Tennis|Volleyball)(?::\s*|\s+with\s+)Family\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FamilySport();

    // Keep open sport titles separate from family and fitness sessions. Only
    // a recognised drop-in section with a bounded age range can waive a fee.
    private static bool Sport(string title) => title is
        "Badminton" or "Basketball" or "Table Tennis" or "Volleyball" or "Soccer" or
        "Pickleball" or "Open Gym" or "Ball Hockey" or "Cricket" or "Multi-Sport";

    private static bool FreeYouthSport(CityData.Row row, string title, int min, int max) =>
        Sport(title) && min < 18 && row.Field("Section") switch
        {
            "Sports - Drop-In" => max <= 18,
            "EYS - Sports Drop-In" => min >= 13 && max <= 24,
            _ => false
        };

    // City drop-in categories can carry a subtitle in either notation.
    // Require a whole label. Never strip additional restrictions from the row.
    private static Dictionary<string, ProgrammePolicy> ReviewedActivities(Source source)
    {
        var result = new Dictionary<string, ProgrammePolicy>(StringComparer.Ordinal);
        foreach (var rule in source.Programmes ?? [])
        {
            if (rule.Activity is not { } name) continue;
            if (rule.Qualifier is not { } qualifier) result.Add(name, rule);
            else
            {
                result.Add($"{name}: {qualifier}", rule);
                result.Add($"{name} ({qualifier})", rule);
            }
        }
        return result;
    }

    private static (int Min, int Max, bool ChildRequired, string Category, string Label)? Audience(
        Source source, CityData.Row row, string title, ProgrammePolicy? activity)
    {
        var family = FamilySport().IsMatch(title);
        var category = family || Sport(title) ? "Sports & fitness" : title switch
        {
            "Leisure Swim" or "Leisure Skate" or "Leisure Swim: Preschool" or
            "Walking/Running Track" or "Yoga" or "Shinny: Child" or "Shinny: Child with Caregiver" or
            "Shinny: Early Years with Caregiver" or "Shinny: Youth" or "Leisure Skate: Child with Caregiver" or
            "Leisure Skate: Early Years with Caregiver" or "Leisure Skate: Youth" or "Figure Skating" or
            "Qigong" or "Tai Chi" or "Meditation" or "Pilates" or "Fit Flow" or "Yoga/Pilates Fusion" or
            "Walking" or "Walk Fit" => "Sports & fitness",
            "Ice Breakdancing" or "Cardio Dance" or "Zumba®" => "Dance",
            "Youth Zone" or "Youth Council" or "Tween Zone" => "Youth activities",
            "Art Club" or "Multi Arts with Family" => "Arts & crafts",
            "Games: Board" or "Games: Chess" or "Games" => "Games",
            "Indoor Playground with Caregiver" or "Open Gym with Caregiver" or "Open Gym with Family" or
            "Open Gym With Family" or "Recreation Fun and Play with Caregiver" => "Family play",
            _ => null
        };
        // A reviewed extension cannot replace an existing age or family rule.
        if (category != null && activity != null) return null;
        category ??= activity?.Category switch
        {
            "swim" or "skate" => "Sports & fitness",
            "dance" => "Dance",
            "movies" => "Movies",
            _ => null
        };
        var max = row.Field("Age Max") == "None" ? 120 : int.TryParse(row.Field("Age Max"), out var age) ? age : -1;
        if (category == null || !int.TryParse(row.Field("Age Min"), out var min) || min is < 0 or > 18 ||
            max < min || max > 120) return null;
        if (activity != null && (min < activity.MinAge || max > activity.MaxAge)) return null;
        if ((title is "Leisure Skate" or "Leisure Swim" || activity?.Audience == "All ages") &&
            (min != 0 || max != 120)) return null;
        if (title == "Leisure Swim: Preschool" && max > 5)
        {
            // The publisher sometimes omits the upper bound. A numeric
            // contradiction or an unreviewed source still fails closed.
            if (row.Field("Age Max") != "None" || source.Programmes?.SingleOrDefault(p =>
                    p is { Category: "swim", Audience: "Preschool" }) is not
                { MinAge: 0, MaxAge: <= 5 } limit || min > limit.MaxAge) return null;
            max = limit.MaxAge;
        }
        if ((category == "Youth activities" || title.StartsWith("Shinny:", StringComparison.Ordinal) ||
            activity == null && title.StartsWith("Leisure Skate:", StringComparison.Ordinal)) && max > 24) return null;

        // Some facilities publish a narrower band, others a generic lower
        // bound of zero. A child must qualify under both published rules.
        if (activity == null && (title.StartsWith("Shinny: ", StringComparison.Ordinal) ||
            title.StartsWith("Leisure Skate: ", StringComparison.Ordinal)) &&
            source.Programmes?.SingleOrDefault(rule => rule.Activity == null && rule.Category == "skate" &&
                title.AsSpan(title.IndexOf(':') + 2).SequenceEqual(rule.Audience)) is { } band)
        {
            min = Math.Max(min, band.MinAge);
            max = Math.Min(max, band.MaxAge);
            if (min > max) return null;
        }

        if (family && min >= 18) return null;
        var child = family || title.Contains("with Family", StringComparison.OrdinalIgnoreCase) ||
            title.Contains("with Caregiver", StringComparison.Ordinal) || title == "Leisure Swim: Preschool" || max < 18;
        // An adult's exact age isn't collected. Avoid age-capped youth or seniors sessions for adult groups.
        if (max is >= 18 and < 120) child = true;
        var label = max < 120 ? $"Ages {min}–{max}" : min > 0 ? $"Ages {min}+" : "All ages";
        return (min, max, child, category, label);
    }
}
