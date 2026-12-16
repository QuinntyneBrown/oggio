using Oggio.Application.Discovery;
using Oggio.Domain;
using Ical.Net;
using Ical.Net.CalendarComponents;
namespace Oggio.Infrastructure.Discovery;

public class CalendarAdapter : IEventAdapter
{
    public string Format => "ical";
    public IEnumerable<Listing> Parse(Source source, string content)
    {
        if (source.Managed && (!content.TrimStart().StartsWith("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase) ||
            !content.TrimEnd().EndsWith("END:VCALENDAR", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Incomplete calendar.");
        var calendar = Calendar.Load(content.Trim());
        if (calendar == null || calendar.Method?.ToUpperInvariant() is not (null or "" or "PUBLISH")) yield break;
        foreach (var item in Confirmed(calendar))
        {
            var start = item.DtStart!.IsFloating ? Facts.ParseDate(item.DtStart.Value.ToString("s"), source.Zone) : item.DtStart.AsUtc;
            var end = item.DtEnd!.IsFloating ? Facts.ParseDate(item.DtEnd.Value.ToString("s"), source.Zone) : item.DtEnd.AsUtc;
            if (Facts.Make(source, item.Summary, item.Location, item.Url?.ToString(), start, end, item.GeographicLocation?.Latitude, item.GeographicLocation?.Longitude) is { } result) yield return result;
        }
    }

    internal static IEnumerable<CalendarEvent> Confirmed(Calendar calendar)
    {
        var cancelled = calendar.Events.Where(item => item.Status?.ToUpperInvariant() == "CANCELLED")
            .Select(item => item.Uid).OfType<string>().ToHashSet(StringComparer.Ordinal);
        foreach (var item in calendar.Events)
        {
            if (item.Status?.ToUpperInvariant() is not (null or "" or "CONFIRMED") ||
                item.Class?.ToUpperInvariant() is not (null or "" or "PUBLIC") ||
                item.Uid != null && cancelled.Contains(item.Uid) || item.IsAllDay ||
                item.DtStart == null || item.DtEnd == null || Attendance.Unavailable(item.Summary) ||
                item.Properties.Any(p => p.Name?.ToUpperInvariant() is "RRULE" or "EXRULE" or "EXDATE" or "RDATE" or "RECURRENCE-ID"))
                continue;
            yield return item;
        }
    }
}
