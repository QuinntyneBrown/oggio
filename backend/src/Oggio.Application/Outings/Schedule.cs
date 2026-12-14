using Oggio.Domain;

namespace Oggio.Application.Outings;

public static class Schedule
{
    public static OutingDay[] Build(Household family, Listing[] events, ITravel travel, DateTimeOffset now, int days, Catalog? catalog = null, bool awaitingCalendars = false)
    {
        var recent = new Queue<string>();
        var mode = family.Answer("cars") == "None" ? "walk" : "drive";
        var limit = family.TravelLimit();
        return Options(family, events, travel, now, days, catalog).Select((day, index) =>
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
        Household family, Listing[] events, ITravel travel, DateTimeOffset now, int days, Catalog? catalog)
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
        var end = today.AddDays(days);
        var nearby = events.Where(x => { var date = LocalDay(x.Start); return date >= today && date < end; })
            .DistinctBy(Verification.Key)
            .Select(x => new Candidate(x, travel.Minutes(home, x, walk)))
            .Where(x => x.Minutes <= limit)
            .ToLookup(x => LocalDay(x.Event.Start));
        for (var i = 0; i < days; i++)
        {
            var date = today.AddDays(i);
            var candidates = nearby[date];
            yield return (date, candidates.Count(), Ranking.Eligible(family, date, now, candidates, buffers, faith));
        }
    }
}
