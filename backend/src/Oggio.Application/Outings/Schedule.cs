using Oggio.Domain;
using System.Security.Cryptography;
using System.Text;

namespace Oggio.Application.Outings;

public static class Schedule
{
    private static string OccurrenceKey(Listing item)
    {
        var (title, _, venue) = Verification.Key(item);
        // The original age decision stays valid only while the publisher's restrictions match.
        var key = FormattableString.Invariant($"{title}\n{venue}\n{item.MinAge}/{item.MaxAge}/{item.ChildRequired}/{item.BirthToMonths}");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    }

    internal static TodaySelection Selection(Household family, Listing[] events, ITravel travel,
        DateTimeOffset now, Catalog catalog, bool merged, IReadOnlySet<string>? mixed = null)
    {
        var home = family.ReadyHome();
        var walk = family.Answer("cars") == "None";
        var buffers = Buffers(family, travel);
        var day = Options(family, events, travel, now, 1, catalog, merged, buffers).Single();
        var picks = Ranking.Choose(day.Eligible, [], mixed);
        return new(day.Date, home.Zone, walk ? "walk" : "drive",
            family.TravelLimit(), day.CheckedCount, day.Eligible.Length,
            [.. picks.Select(p => new SelectedOccurrence(p.Event.Start, OccurrenceKey(p.Event), p.Minutes))], buffers);
    }

    internal static TodaySelection? ActiveSelection(Household family, DateOnly date, DateTimeOffset now) =>
        family.Today is { } saved && saved.Date == date && saved.Active(now) ? saved : null;

    internal static int? RetainedMinutes(TodaySelection? saved, Listing item) =>
        saved?.Events.FirstOrDefault(p => p.Start == item.Start && p.Key == OccurrenceKey(item))?.Minutes;

    private static OutingDay Retain(Household family, TodaySelection saved, Listing[] events, ITravel travel,
        DateTimeOffset now, bool awaitingCalendars)
    {
        var walk = saved.Mode == "walk";
        var home = family.ReadyHome() with { Zone = saved.Zone };
        var answers = new Dictionary<string, string[]>(family.Answers)
        {
            ["cars"] = [walk ? "None" : "One"],
            ["travel"] = [saved.Limit.ToString(System.Globalization.CultureInfo.InvariantCulture)]
        };
        var today = family with { Home = home, Answers = answers };
        var chosen = new List<Candidate>();
        foreach (var pick in saved.Events)
        {
            var item = events.FirstOrDefault(e => e.Start == pick.Start && OccurrenceKey(e) == pick.Key);
            if (item != null) chosen.Add(new(item, pick.Minutes));
        }
        var buffers = Buffers(family, travel, saved);
        var available = Ranking.RecheckSelection(today, saved.Date, now, chosen, buffers);
        // Preserve the pre-edit choice order within each group, with reservations first.
        var picks = Ranking.Describe(today, [.. available.OrderByDescending(p => p.TodayPlanId.HasValue)]);
        return new(saved.Date, picks, saved.CheckedCount, saved.Limit, saved.Mode,
            PlanLabel(family, saved.Date), saved.OptionCount, RecheckAfter(saved.Zone, now, available, picks, awaitingCalendars),
            awaitingCalendars);
    }

    private static string? PlanLabel(Household family, DateOnly date)
    {
        var plan = family.Plans.Where(p => p.Day == date.DayOfWeek.ToString()).MinBy(p => p.Start, StringComparer.Ordinal);
        return plan == null ? null : ReasonText.PlanLabel(plan);
    }

    public static OutingDay[] Build(Household family, Listing[] events, ITravel travel, DateTimeOffset now, int days, Catalog? catalog = null,
        bool awaitingCalendars = false, bool merged = false, IReadOnlySet<string>? mixed = null)
    {
        var recent = new Queue<string>();
        var mode = family.Answer("cars") == "None" ? "walk" : "drive";
        var limit = family.TravelLimit();
        return Options(family, events, travel, now, days, catalog, merged).Select((day, index) =>
        {
            var retained = index == 0 && ActiveSelection(family, day.Date, now) is { } saved
                ? Retain(family, saved, events, travel, now, awaitingCalendars) : null;
            var picks = retained?.Picks ?? Ranking.Recommend(family, day.Eligible, recent, mixed);
            // Across a rolling week, lead with a qualifying activity not already featured.
            recent.Enqueue(picks.FirstOrDefault()?.Title ?? "");
            if (recent.Count > 6) recent.Dequeue();
            return retained ?? new OutingDay(day.Date, picks, day.CheckedCount, limit, mode,
                PlanLabel(family, day.Date), day.Eligible.Length,
                index == 0 ? RecheckAfter(family.ReadyHome().Zone, now, day.Eligible, picks, awaitingCalendars) : null,
                index == 0 && awaitingCalendars);
        }).ToArray();
    }

    // Send a relative deadline. Neither a traveller's device zone nor an inaccurate wall clock
    // should cause the forecast to show yesterday as today. Account for 23- and 25-hour days.
    private static int RecheckAfter(string zoneName, DateTimeOffset now, RankedOuting[] eligible, Pick[] picks, bool awaitingCalendars)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneName);
        var tomorrow = TimeZoneInfo.ConvertTime(now, zone).Date.AddDays(1);
        while (zone.IsInvalidTime(tomorrow)) tomorrow = tomorrow.AddMinutes(1);
        DateTimeOffset next = TimeZoneInfo.ConvertTimeToUtc(tomorrow, zone);
        foreach (var option in eligible)
        {
            if (!picks.Any(p => p.Title == option.Event.Title && p.Url == option.Event.Url)) continue;
            var leave = option.Event.Start.AddMinutes(-option.Minutes);
            if (leave < next) next = leave;
        }
        return Math.Clamp((int)(next - now).TotalSeconds + 1, 1, awaitingCalendars ? 20 : 7200);
    }

    internal static Dictionary<Guid, int> Buffers(Household family, ITravel travel, TodaySelection? saved = null)
    {
        var home = family.ReadyHome();
        var walk = saved == null ? family.Answer("cars") == "None" : saved.Mode == "walk";
        int Buffer(Guid id, string where) =>
            saved?.PlanBuffers?.TryGetValue(id, out var minutes) == true
                ? minutes : travel.PlanBuffer(home, where, walk);
        return family.Plans.ToDictionary(p => p.Id, p => Buffer(p.Id, p.Where));
    }

    public static IEnumerable<(DateOnly Date, int CheckedCount, RankedOuting[] Eligible)> Options(
        Household family, Listing[] events, ITravel travel, DateTimeOffset now, int days, Catalog? catalog, bool merged = false,
        IReadOnlyDictionary<Guid, int>? buffers = null)
    {
        var home = family.ReadyHome();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(home.Zone);
        DateOnly LocalDay(DateTimeOffset instant) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);
        var today = LocalDay(now);
        var walk = family.Answer("cars") == "None";
        var limit = family.TravelLimit();
        var faith = catalog?.Faiths.GetValueOrDefault(family.Answer("faith") ?? "");
        buffers ??= Buffers(family, travel);
        // Count nearby listings before applying age, plan and verification exclusions.
        // Rule out distant dates cheaply before converting to local time. The
        // actual date still uses the household zone, including daylight changes.
        var earliest = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-14);
        var latest = today.AddDays(days).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(14);
        var seen = merged ? null : new HashSet<(string, DateTimeOffset, string)>();
        var nearby = new List<Candidate>?[days];
        foreach (var item in events)
        {
            if (item.Start.UtcDateTime < earliest || item.Start.UtcDateTime >= latest) continue;
            var index = LocalDay(item.Start).DayNumber - today.DayNumber;
            if (index < 0 || index >= days || seen != null && !seen.Add(Verification.Key(item))) continue;
            var minutes = travel.Minutes(home, item, walk);
            if (minutes <= limit) (nearby[index] ??= []).Add(new(item, minutes));
        }
        for (var i = 0; i < days; i++)
        {
            var date = today.AddDays(i);
            var candidates = nearby[i];
            yield return (date, candidates?.Count ?? 0, candidates == null
                ? [] : Ranking.Eligible(family, date, now, candidates, buffers, faith));
        }
    }
}
