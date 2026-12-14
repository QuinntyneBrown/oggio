using Oggio.Domain;

namespace Oggio.Application.Outings;

public static class Schedule
{
    public static OutingDay[] Build(Household family, Listing[] events, ITravel travel, DateTimeOffset now, int days, Catalog? catalog = null,
        bool awaitingCalendars = false, bool merged = false)
    {
        var recent = new Queue<string>();
        var mode = family.Answer("cars") == "None" ? "walk" : "drive";
        var limit = family.TravelLimit();
        return Options(family, events, travel, now, days, catalog, merged).Select((day, index) =>
        {
            var picks = Ranking.Recommend(family, day.Eligible, recent);
            // Across a rolling week, lead with a qualifying activity not already featured.
            recent.Enqueue(picks.FirstOrDefault()?.Title ?? "");
            if (recent.Count > 6) recent.Dequeue();
            var plan = family.Plans.Where(p => p.Day == day.Date.DayOfWeek.ToString()).MinBy(p => p.Start, StringComparer.Ordinal);
            return new OutingDay(day.Date, picks, day.CheckedCount, limit, mode,
                plan == null ? null : ReasonText.PlanLabel(plan), day.Eligible.Length,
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

    public static IEnumerable<(DateOnly Date, int CheckedCount, RankedOuting[] Eligible)> Options(
        Household family, Listing[] events, ITravel travel, DateTimeOffset now, int days, Catalog? catalog, bool merged = false)
    {
        var home = family.ReadyHome();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(home.Zone);
        DateOnly LocalDay(DateTimeOffset instant) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);
        var today = LocalDay(now);
        var walk = family.Answer("cars") == "None";
        var limit = family.TravelLimit();
        var faith = catalog?.Faiths.GetValueOrDefault(family.Answer("faith") ?? "");
        var buffers = family.Plans.ToDictionary(plan => plan.Id, plan => travel.PlanBuffer(home, plan.Where, walk));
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
