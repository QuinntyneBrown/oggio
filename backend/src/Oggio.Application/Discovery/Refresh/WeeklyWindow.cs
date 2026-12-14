using System.Text;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

internal static class WeeklyWindow
{
    // Never follow a link from downloaded HTML. Append only the ISO date
    // of a Monday to the reviewed directory, preserving all query filters.
    public static async Task<List<Listing>> Read(Source source, IWeeklyCalendar reader,
        IFetcher fetch, DateTimeOffset now, CancellationToken token)
    {
        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, source.Zone).Date);
        var stop = first.AddDays(14);
        var monday = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));
        var remaining = 4 * 1024 * 1024;
        var centre = await fetch.Read(source with { Url = source.Weekly!.Centre }, null, token);
        if (centre?.Body is not { } html || (remaining -= Encoding.UTF8.GetByteCount(html)) < 0 ||
            !reader.ConfirmsCentre(source, html))
            throw new InvalidDataException("Could not confirm the centre, address and timetable.");
        var items = new List<Listing>();
        for (; monday < stop; monday = monday.AddDays(7))
        {
            var page = source with
            {
                Url = new Uri(source.Url, FormattableString.Invariant($"{monday:yyyy-MM-dd}{source.Url.Query}"))
            };
            var download = await fetch.Read(page, null, token);
            if (download?.Body is not { } body || (remaining -= Encoding.UTF8.GetByteCount(body)) < 0)
                throw new InvalidDataException("Incomplete weekly timetable.");
            foreach (var item in reader.Parse(page, body))
            {
                var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(item.Start, source.Zone).Date);
                if (day < monday || day >= monday.AddDays(7) || item.Url != page.Url.AbsoluteUri)
                    throw new InvalidDataException("Unexpected date or link on weekly timetable.");
                if (first <= day && day < stop) items.Add(item);
            }
        }
        return items;
    }
}
