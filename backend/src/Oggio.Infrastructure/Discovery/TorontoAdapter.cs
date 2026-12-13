using System.Globalization;
using System.Text.Json;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed class TorontoAdapter : IEventAdapter
{
    public string Format => "toronto-drop-in";

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;
        var result = root.GetProperty("result");
        var records = result.GetProperty("records");
        if (!root.GetProperty("success").GetBoolean() || result.GetProperty("total").GetInt32() != records.GetArrayLength())
            throw new InvalidDataException("The drop-in schedule is incomplete.");

        foreach (var row in records.EnumerateArray())
        {
            string? Field(string key) => row.TryGetProperty(key, out var field) ? field.ToString() : null;
            var title = Field("Course Title");
            var id = Field("Location ID");
            if (title is not ("Leisure Swim" or "Leisure Skate") || Field("Age Min") != "0" || Field("Age Max") != "None" ||
                id == null || !int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out _) ||
                !source.Venues.TryGetValue(id, out var place) || string.IsNullOrWhiteSpace(place.Name)) continue;

            var day = Field("First Date");
            if (day != Field("Last Date") ||
                !DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
                Field("DayOftheWeek") != date.DayOfWeek.ToString()) continue;

            DateTimeOffset? Time(string hours, string minutes)
            {
                if (!int.TryParse(Field(hours), out var hour) || hour is < 0 or > 23 ||
                    !int.TryParse(Field(minutes), out var minute) || minute is < 0 or > 59) return null;
                return Facts.ParseDate(FormattableString.Invariant($"{day}T{hour:00}:{minute:00}:00"), source.Zone);
            }
            var link = "https://www.toronto.ca/explore-enjoy/parks-recreation/places-spaces/parks-and-recreation-facilities/location/?id=" + id;
            if (Facts.Make(source, title, id, link, Time("Start Hour", "Start Minute"), Time("End Hour", "End Min")) is { } item)
                yield return item;
        }
    }
}
