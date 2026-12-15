using System.Text.Json.Nodes;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class LocalProgramAdapter
{
    // Both the public details panel and the event metadata have to confirm
    // the session. The guide is never the source for ages, time or admission.
    private Listing? VenueProgramme(Source source, VenueCalendar policy, IDocument page)
    {
        if (CalendarIndex.Restricted(page) || page.QuerySelector("base[href]") != null ||
            page.QuerySelectorAll("link[rel=canonical]") is not [var canonical] ||
            canonical.GetAttribute("href") != source.Url.AbsoluteUri ||
            CalendarIndex.SessionStart(source.Url, source.Zone) is not { } expected ||
            page.QuerySelectorAll("h1.event-title") is not [var title] ||
            page.QuerySelectorAll("[aria-label='Event location'] a") is not [var place] ||
            page.QuerySelectorAll("[aria-label='Event date']") is not [var date] ||
            page.QuerySelectorAll("[aria-label='Event time']") is not [var times] ||
            page.QuerySelectorAll(".event-content") is not [var description] ||
            Text(place) != policy.Venue || SchemaAdapter.Scheduled(page).ToArray() is not [var programme] ||
            programme.Name != Text(title) || programme.MinAge != 0 || programme.MaxAge != 120 ||
            programme.Location["name"]?.ToString() != policy.Venue ||
            programme.Location["address"] is not JsonObject address ||
            address["streetAddress"]?.ToString() != policy.Street) return null;

        var body = Text(description);
        var data = programme.Data;
        var evidence = programme.Name + " " + body + " " + data["description"] + " " +
            string.Join(' ', page.QuerySelectorAll("[aria-label='Event age groups']").Select(Text));
        if (evidence.Length > 16000 || Attendance.Unavailable(evidence) || Attendance.AgeLimited(evidence) ||
            !Attendance.InPerson(evidence, policy.Venue) ||
            !FamilyVisit().IsMatch(body) && !Attendance.AllAges(body)) return null;

        if (data["eventStatus"] == null || data["eventAttendanceMode"] == null ||
            Facts.ParseDate(data["startDate"]?.ToString(), source.Zone) is not { } start ||
            Facts.ParseDate(data["endDate"]?.ToString(), source.Zone) is not { } end ||
            start != expected || !ShowsSchedule(source, date, times, start, end)) return null;
        var (free, donation, quote) = TicketPrices.Visible(page);
        var conflicting = free && programme.Price > 0 ||
            !free && programme.Price == 0 && page.QuerySelector(".price,.price-free") != null;
        var price = conflicting ? null : free ? 0 : programme.Price;
        var item = Facts.Make(source, programme.Name, policy.Venue, null, start, end, price: price);
        return item == null ? null : item with
        {
            Provider = "City of Mississauga", Audience = "Family",
            DonationRequested = donation, TicketQuote = price == null ? quote : null,
            Category = string.Join(", ", (activities?.InFields([body]) ?? []).Prepend("Arts and culture"))
        };
    }

    private static bool ShowsSchedule(Source source, IElement date, IElement times,
        DateTimeOffset start, DateTimeOffset end)
    {
        var day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(start, source.Zone);
        var finish = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(end, source.Zone);
        static string Clock(DateTimeOffset time) => time.ToString("h:mm tt", Culture);
        var displayed = Text(times).Replace(".", "").Replace('–', '-');
        return day.Date == finish.Date && day.Second == 0 && finish.Second == 0 &&
            Text(date) == day.ToString("dddd, MMMM d, yyyy", Culture) &&
            displayed.Equals($"{Clock(day)} - {Clock(finish)}", StringComparison.OrdinalIgnoreCase);
    }
}
