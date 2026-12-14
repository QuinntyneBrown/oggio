using Oggio.Domain;

namespace Oggio.Application.Outings;

public static class Schedule
{
    public static OutingDay[] Build(Household family, Listing[] events, ITravel travel, DateTimeOffset now, int days, Catalog? catalog = null)
    {
        var recent = new Queue<string>();
        var mode = family.Answer("cars") == "None" ? "walk" : "drive";
        var limit = family.TravelLimit();
        return Options(family, events, travel, now, days, catalog).Select(day =>
        {
            var picks = Ranking.Recommend(family, day.Eligible, recent);
            // Rotate repeated leads over the last three dates. Keep empty days and single-activity weeks honest.
            recent.Enqueue(picks.FirstOrDefault()?.Title ?? "");
            if (recent.Count > 3) recent.Dequeue();
            var plan = family.Plans.Where(p => p.Day == day.Date.DayOfWeek.ToString()).MinBy(p => p.Start, StringComparer.Ordinal);
            return new OutingDay(day.Date, picks, day.CheckedCount, limit, mode,
                plan == null ? null : ReasonText.PlanLabel(plan), day.Eligible.Length);
        }).ToArray();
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
