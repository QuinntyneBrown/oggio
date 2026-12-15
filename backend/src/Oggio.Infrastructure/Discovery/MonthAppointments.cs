using System.Text;
using System.Text.Json;
using AngleSharp.Dom;
using Oggio.Application.Discovery;
using static Oggio.Infrastructure.Discovery.Attendance;

namespace Oggio.Infrastructure.Discovery;

public sealed partial class MonthCalendar
{
    public bool NeedsAppointment(CalendarLink link) => link is Card { Summary.Price: null };

    // A recurring ad can include holidays when the venue closes early or
    // never opens. Read the public day cells and compare the corresponding
    // appointment clocks as printed local hours. Do not run widget code.
    public CalendarLink[] MatchAppointments(Source source, CalendarLink[] links, DateOnly first, string content)
    {
        if (source.Series?.Appointments is not { Approved: true } board)
            throw new InvalidDataException("No approved public timetable.");
        using var page = CalendarIndex.Canonical(content, board.Url);
        const string hidden = "[hidden],[aria-hidden=true],template,del";
        if (page.QuerySelectorAll(".rsHeader h2") is not [var month] ||
            WordsIn(month) != first.ToString("MMM, yyyy", English) ||
            !page.QuerySelectorAll("footer p, footer address").Any(e =>
                e.Closest(hidden) == null && e.QuerySelector(hidden) == null && WordsIn(e) == board.PublishedAddress))
            throw new InvalidDataException("Unexpected month or address in the public timetable.");
        var elements = page.QuerySelectorAll(".rsContentTable .rsApt[id]").ToLookup(e => e.Id);
        var entries = ScheduleRows(page);
        var byClock = entries.ToLookup(a => (a.Subject, a.Start));
        var byId = entries.ToLookup(a => a.Id);
        var matches = new List<CalendarLink>();
        foreach (var link in links)
        {
            if (link is not Card { Summary.Price: null } card)
            {
                matches.Add(link);
                continue;
            }
            var e = card.Summary;
            var day = card.Date.ToString("M/d/yyyy", English);
            var dated = card.Date.ToString("yyyy-MM-dd", English);
            if (e.Venue != board.Venue || e.Street != board.Street || e.City != board.City ||
                byClock[(e.Title, e.Start.ToString("yyyy/MM/dd HH:mm", English))].ToArray() is not [var appointment] ||
                appointment is not
                    { Visible: true, TimeZoneID: "", DomElements: [var id], Id.Length: > 0 and <= 80 } ||
                byId[appointment.Id].Count() != 1 ||
                appointment.ToolTip != e.Title || appointment.End != e.End.ToString("yyyy/MM/dd HH:mm", English) ||
                appointment.Attributes?.StartText != "Start: " + day || appointment.Attributes.EndText != "End: " + day ||
                elements[id].ToArray() is not [var shown] || shown.Closest(hidden) != null || shown.QuerySelector(hidden) != null ||
                shown.GetAttribute("title") != e.Title || WordsIn(shown) != e.Title ||
                shown.Closest("td")?.QuerySelectorAll("a.rsDateHeader") is not [var cell] ||
                cell.GetAttribute("title") != day || cell.GetAttribute("href") != "#" + dated ||
                cell.Closest(hidden) != null) continue;
            matches.Add(card with { ConfirmedHours = true });
        }
        return [.. matches];
    }

    private sealed record DateLabels(string? StartText, string? EndText);
    private sealed record Row(string[]? DomElements, string? Id, bool Visible, string? Subject, string? ToolTip,
        string? TimeZoneID, string? Start, string? End, DateLabels? Attributes);

    private static readonly JsonSerializerOptions ReadRows = new() { PropertyNameCaseInsensitive = true };

    private static Row[] ScheduleRows(IDocument page)
    {
        const string marker = "\"appointments\":";
        if (page.QuerySelectorAll("script:not([src])").Select(s => s.TextContent)
            .Where(t => t.Contains("$create(Telerik.Web.UI.RadScheduler,", StringComparison.Ordinal)).ToArray()
            is not [var script] || script.Length > 1024 * 1024)
            throw new InvalidDataException("No unique public appointment data.");
        var position = script.IndexOf(marker, StringComparison.Ordinal);
        if (position < 0 || position != script.LastIndexOf(marker, StringComparison.Ordinal))
            throw new InvalidDataException("Missing or ambiguous public appointment data.");
        var offset = position + marker.Length;
        try
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(script[offset..]));
            var json = JsonSerializer.Deserialize<string>(ref reader);
            if (json == null || JsonSerializer.Deserialize<Row[]>(json, ReadRows) is not { Length: <= 2048 } rows ||
                rows.Any(x => x == null)) throw new InvalidDataException("Invalid public appointment data.");
            return rows;
        }
        catch (JsonException ex) { throw new InvalidDataException("Malformed public appointment data.", ex); }
    }
}
