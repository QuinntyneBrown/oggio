using Oggio.Application.Discovery;
using Oggio.Domain;
using Ical.Net;
namespace Oggio.Infrastructure.Discovery;

public class CalendarAdapter : IEventAdapter
{
    public string Format => "ical";
    public IEnumerable<Listing> Parse(Source source, string content)
    {
        var calendar = Calendar.Load(content.Trim());
        if (calendar == null) yield break; foreach (var item in calendar.Events)
        {
            if (item.Status == "CANCELLED" || item.IsAllDay || item.DtStart == null || item.DtEnd == null) continue;
            var start = item.DtStart.IsFloating ? Facts.ParseDate(item.DtStart.Value.ToString("s"), source.Zone) : item.DtStart.AsUtc;
            var end = item.DtEnd.IsFloating ? Facts.ParseDate(item.DtEnd.Value.ToString("s"), source.Zone) : item.DtEnd.AsUtc;
            if (Facts.Make(source, item.Summary, item.Location, item.Url?.ToString(), start, end, item.GeographicLocation?.Latitude, item.GeographicLocation?.Longitude) is { } result) yield return result;
        }
    }
}
