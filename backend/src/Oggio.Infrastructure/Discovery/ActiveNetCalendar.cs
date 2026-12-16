using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Oggio.Application.Discovery;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

// A municipality's public registration catalogue, read without an account.
// Search one reviewed part of it for the next two weeks. The list supplies the
// title, branch, ages and single dates. A weekly programme's dates come only
// from its own date page. Never read prices, enrolment or participant data.
public sealed partial class ActiveNetCalendar : IPatternCalendar
{
    private const int Days = 14;
    private const int PageSize = 20;
    private static readonly string[] Weekdays = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

    public string Format => "local-activenet";

    private static int Number(string? cursor) => cursor == null ? 1 :
        int.TryParse(cursor, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is >= 2 and <= 12
            ? n : throw new InvalidDataException("Invalid catalogue page number.");

    public Uri Page(Source source, DateOnly first, string? cursor) =>
        cursor == null ? source.Url : new(source.Url.AbsoluteUri + "&page=" + Number(cursor).ToString(CultureInfo.InvariantCulture));

    public Submission? Form(Source source, DateOnly first, string? cursor)
    {
        var scope = source.Activities ?? throw new InvalidDataException("Missing catalogue scope.");
        var body = JsonSerializer.Serialize(new
        {
            activity_search_pattern = new
            {
                date_after = first.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                date_before = first.AddDays(Days - 1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                activity_type_ids = scope.Types,
                activity_department_ids = scope.Departments
            },
            activity_transfer_pattern = new { }
        });
        return new(body, FormattableString.Invariant(
            $"{{\"order_by\":\"\",\"page_number\":{Number(cursor)},\"total_records_per_page\":{PageSize}}}"));
    }

    private static int Count(JsonElement root, string field) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(field, out var value) &&
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var n) ? n : -1;

    private static JsonElement Part(JsonElement root, string field, JsonValueKind kind) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(field, out var value) && value.ValueKind == kind
            ? value : throw new InvalidDataException("Unexpected catalogue response.");

    private static JsonElement Items(JsonElement root)
    {
        var rows = Part(Part(root, "body", JsonValueKind.Object), "activity_items", JsonValueKind.Array);
        return rows.GetArrayLength() <= PageSize ? rows : throw new InvalidDataException("Excessive catalogue page.");
    }

    public string? NextCursor(string content, int page = 1)
    {
        using var json = JsonDocument.Parse(content);
        var info = Part(Part(json.RootElement, "headers", JsonValueKind.Object), "page_info", JsonValueKind.Object);
        var total = Count(info, "total_records");
        var last = Count(info, "total_page");
        if (Count(info, "page_number") != page || Count(info, "total_records_per_page") != PageSize ||
            total is < 0 or > 12 * PageSize || last != Math.Max(1, (total + PageSize - 1) / PageSize) || page > last ||
            Items(json.RootElement).GetArrayLength() != Math.Min(PageSize, total - (page - 1) * PageSize))
            throw new InvalidDataException("Missing or excessive catalogue pages.");
        return page == last ? null : (page + 1).ToString(CultureInfo.InvariantCulture);
    }

    private sealed record Programme(int Id, string Title, string Venue, int Min, int Max, string Audience, bool Single,
        string? Day, string? Weekday, string? Hours, string? Last);

    [GeneratedRegex(@"\b(?:famil(?:y|ies)|bab(?:y|ies)|toddlers?|kids?|child(?:ren)?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WithChildren();

    private static bool Flag(JsonElement row, string field, bool expected) =>
        row.TryGetProperty(field, out var value) && value.ValueKind == (expected ? JsonValueKind.True : JsonValueKind.False);

    private static Programme? Read(Source source, JsonElement row)
    {
        var id = Count(row, "id");
        if (id <= 0 || Count(row, "item_type") != 1 || !Flag(row, "parent_activity", false) || Count(row, "num_of_sub_activities") != 0 ||
            row.Field("name") is not { Length: > 0 } name ||
            !row.TryGetProperty("location", out var place) || place.Field("label") is not { Length: > 0 } venue ||
            !source.Venues.ContainsKey(venue) ||
            !row.TryGetProperty("urgent_message", out var notice) || notice.Field("status_description") != "" ||
            Count(row, "total_open") == 0) return null;
        var title = WebUtility.HtmlDecode(name);
        if (Attendance.Unavailable(title) || Attendance.AdultOnly(title)) return null;

        // The publisher's upper limit is exclusive. Count only whole years
        // that sit entirely inside the range. Weeks are never reviewed.
        int Months(string bound) => Count(row, $"age_{bound}_week") != 0 ? -1 :
            Count(row, $"age_{bound}_year") is >= 0 and <= 120 and var years &&
            Count(row, $"age_{bound}_month") is >= 0 and <= 11 and var months ? years * 12 + months : -1;
        var low = Months("min");
        var high = Months("max");
        if (low < 0 || high < 0) return null;
        var min = (low + 11) / 12;
        var max = high == 0 ? 120 : high / 12 - 1;
        // An adult's exact age isn't collected, so skip older adult programmes.
        if (min > max || min > 18) return null;
        var label = max == 120 ? min == 0 ? "All ages" : $"Ages {min}+" :
            WebUtility.HtmlDecode(row.Field("ages") ?? "") is { Length: > 0 and <= 64 } text ? text : $"Ages {min}–{max}";
        var single = Flag(row, "only_one_day", true);
        if (!single && !Flag(row, "only_one_day", false)) return null;
        return new(id, title, venue, min, max, label, single,
            row.Field("date_range_start"), row.Field("days_of_week"), row.Field("time_range"), row.Field("date_range_end"));
    }

    private static Listing? Session(Source source, Programme item, DateOnly day, TimeOnly from, TimeOnly to)
    {
        DateTimeOffset? At(TimeOnly time) => Facts.ParseDate(
            day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "T" + time.ToString("HH:mm", CultureInfo.InvariantCulture), source.Zone);
        var link = new Uri(source.Url, "../../activity/search/detail/" + item.Id.ToString(CultureInfo.InvariantCulture));
        var listing = Facts.Make(source, item.Title, item.Venue, link.AbsoluteUri, At(from), At(to), min: item.Min, max: item.Max);
        return listing == null ? null : listing with
        {
            Provider = source.Url.Host, Category = "Library", Audience = item.Audience,
            ChildRequired = item.Max < 120 || item.Min == 0 && WithChildren().IsMatch(item.Title)
        };
    }

    private static bool Clock(string text, out TimeOnly time)
    {
        time = new(12, 0);
        return text == "Noon" ||
            TimeOnly.TryParseExact(text, "h:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }

    public IEnumerable<Listing> Parse(Source source, string content)
    {
        using var json = JsonDocument.Parse(content);
        foreach (var row in Items(json.RootElement).EnumerateArray())
        {
            if (Read(source, row) is not { Single: true } item ||
                !DateOnly.TryParseExact(item.Day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ||
                item.Weekday != Weekdays[(int)day.DayOfWeek] ||
                item.Hours?.Split(" - ") is not [var open, var close] ||
                !Clock(open, out var from) || !Clock(close, out var to)) continue;
            if (Session(source, item, day, from, to) is { } listing) yield return listing;
        }
    }

    private static Uri Dates(Source source, int id) => new(source.Url,
        "../activity/detail/meetingandregistrationdates/" + id.ToString(CultureInfo.InvariantCulture) + source.Url.Query);

    // The list names the weekday and the first and last dates. That is enough
    // to order the date pages by the next likely session, never to list one.
    private static DateOnly? Next(Programme item, DateOnly first)
    {
        if (!DateOnly.TryParseExact(item.Day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var begin) ||
            !DateOnly.TryParseExact(item.Last, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end) ||
            item.Weekday?.Split(',', StringSplitOptions.TrimEntries) is not { Length: > 0 } days) return null;
        for (var offset = 0; offset < Days; offset++)
        {
            var day = first.AddDays(offset);
            if (day >= begin && day <= end && days.Contains(Weekdays[(int)day.DayOfWeek])) return day;
        }
        return null;
    }

    public IEnumerable<(Uri Url, DateOnly Next)> Patterns(Source source, string page, DateOnly first)
    {
        using var json = JsonDocument.Parse(page);
        return Items(json.RootElement).EnumerateArray().Select(row => Read(source, row))
            .Where(item => item is { Single: false }).Select(item => (Url: Dates(source, item!.Id), Next: Next(item, first)))
            .Where(link => link.Next != null).Select(link => (link.Url, link.Next!.Value)).Distinct().ToArray();
    }

    private static bool Date(JsonElement row, string field, out DateOnly day)
    {
        day = default;
        return row.ValueKind == JsonValueKind.Object && row.TryGetProperty(field, out var value) &&
            value.ValueKind == JsonValueKind.String &&
            DateOnly.TryParseExact(value.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
    }

    private static bool Time(JsonElement row, string field, out TimeOnly time)
    {
        time = default;
        return row.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String &&
            TimeOnly.TryParseExact(value.GetString(), "HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }

    // Any part of the date page that isn't understood drops the whole
    // programme. A partial reading could list a cancelled week.
    public IEnumerable<Listing> Repeats(Source source, string page, Uri pattern, string content, DateOnly first)
    {
        using var list = JsonDocument.Parse(page);
        var item = Items(list.RootElement).EnumerateArray().Select(row => Read(source, row))
            .SingleOrDefault(row => row is { Single: false } && Dates(source, row.Id) == pattern);
        if (item == null) return [];
        using var json = JsonDocument.Parse(content);
        var dates = Part(Part(json.RootElement, "body", JsonValueKind.Object), "meeting_and_registration_dates", JsonValueKind.Object);
        var runs = Part(dates, "activity_patterns", JsonValueKind.Array);
        if (Count(dates, "activity_id") != item.Id || !Flag(dates, "no_meeting_dates", false) ||
            Part(dates, "additional_dates", JsonValueKind.Array).GetArrayLength() != 0 ||
            runs.GetArrayLength() is < 1 or > 24) return [];

        var sessions = new SortedDictionary<DateTime, (DateOnly Day, TimeOnly From, TimeOnly To)>();
        foreach (var run in runs.EnumerateArray())
        {
            if (!Date(run, "beginning_date", out var begin) || !Date(run, "ending_date", out var end) || end < begin ||
                run.Field("weeks_of_month") != "" ||
                !run.TryGetProperty("exception_dates", out var skipped) || skipped.ValueKind != JsonValueKind.Array ||
                !run.TryGetProperty("pattern_dates", out var slots) || slots.ValueKind != JsonValueKind.Array ||
                slots.GetArrayLength() is < 1 or > 14) return [];
            var closed = new HashSet<DateOnly>();
            foreach (var entry in skipped.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.String || !DateOnly.TryParseExact(entry.GetString(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var off)) return [];
                closed.Add(off);
            }
            foreach (var slot in slots.EnumerateArray())
            {
                if (slot.ValueKind != JsonValueKind.Object || slot.Field("weekdays") is not { Length: > 0 } names ||
                    !Time(slot, "starting_time", out var from) || !Time(slot, "ending_time", out var to)) return [];
                var days = names.Split(',', StringSplitOptions.TrimEntries);
                if (days.Distinct().Count() != days.Length || days.Any(name => !Weekdays.Contains(name))) return [];
                for (var offset = 0; offset < Days; offset++)
                {
                    var day = first.AddDays(offset);
                    if (day < begin || day > end || closed.Contains(day) || !days.Contains(Weekdays[(int)day.DayOfWeek])) continue;
                    // Two different sessions at the same start are ambiguous.
                    if (!sessions.TryAdd(day.ToDateTime(from), (day, from, to))) return [];
                }
            }
        }
        return sessions.Values.Select(slot => Session(source, item, slot.Day, slot.From, slot.To)).OfType<Listing>().ToArray();
    }
}
