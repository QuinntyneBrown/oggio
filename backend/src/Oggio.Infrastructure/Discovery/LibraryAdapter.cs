using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed class LibraryAdapter : IEventAdapter
{
    public string Format => "toronto-library";

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var document = JsonDocument.Parse(content);
        foreach (var row in CityData.Records(document, "EventID", "LocationName", "Title", "Status", "IsFull",
            "RegistrationClosed", "RegistrationIsFull", "Audiences", "StartTime", "EndTime", "StartDateLocal"))
        {
            var id = row.Field("EventID");
            var branch = row.Field("LocationName");
            var title = row.Field("Title");
            if (id is not { Length: 24 } || !id.All(char.IsAsciiHexDigit) ||
                branch == null || !source.Venues.ContainsKey(branch) ||
                row.Field("Status") is not ("ACTIVE" or "UPCOMING") ||
                !False(row.Field("IsFull")) || !False(row.Field("RegistrationClosed")) ||
                row.Field("RegistrationIsFull") is { } full && full != "None" && !False(full) ||
                Attendance.Unavailable(title) || Audience(row.Field("Audiences")) is not { } audience) continue;

            var start = row.Field("StartTime");
            var end = row.Field("EndTime");
            if (start is null || end is null ||
                !DateTime.TryParseExact(start, "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local) ||
                !DateTime.TryParseExact(end, "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ||
                local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) != row.Field("StartDateLocal")) continue;

            var url = "https://tpl.bibliocommons.com/events/" + id;
            if (Facts.Make(source, title, branch, url, Facts.ParseDate(start, source.Zone), Facts.ParseDate(end, source.Zone),
                min: audience.Min, max: audience.Max) is { } item)
                yield return item with
                {
                    Category = row.Field("EventTypes") is { Length: <= 180 } category ? category : null,
                    Audience = audience.Label,
                    ChildRequired = !audience.Adults,
                    Provider = "Toronto Public Library"
                };
        }
    }

    private static bool False(string? text) => bool.TryParse(text, out var flag) && !flag;

    // A library audience is a list of age bands. Never fill a gap between two eligible groups.
    private static (int Min, int Max, bool Adults, string Label)? Audience(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var adults = false;
        var preschool = false;
        var school = false;
        var teens = false;
        foreach (var band in value.Split(',', StringSplitOptions.TrimEntries))
        {
            switch (band)
            {
                case "Adults (18+)": adults = true; break;
                case "Preschool Children (0-5)": preschool = true; break;
                case "School Age Children (6-12)": school = true; break;
                case "Teens (13-17)": teens = true; break;
                case "Older Adults": case "Younger Adults (18-24)": break;
                default: return null;
            }
        }
        if (preschool && teens && !school) return null;
        if (!preschool && !school && !teens) return adults ? (18, 120, true, "Adults 18+") : null;
        var min = preschool ? 0 : school ? 6 : 13;
        var max = teens ? 17 : school ? 12 : 5;
        return (min, max, adults, $"Ages {min}–{max}" + (adults ? " and adults" : ""));
    }
}
