using Oggio.Domain;
namespace Oggio.Application.Outings;

public static class Schedule
{
    public static OutingDay[] Build(Household family, Listing[] events, ITravel travel, DateTimeOffset now, int days, Catalog? catalog = null)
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
        return Enumerable.Range(0, days).Select(i => today.AddDays(i)).Select(date =>
        {
            var picks = Ranking.ForDay(family, date, now, nearby[date], buffers, faith);
            var plan = family.Plans.Where(p => p.Day == date.DayOfWeek.ToString()).MinBy(p => p.Start, StringComparer.Ordinal);
            return new OutingDay(date, picks, nearby[date].Count(), limit, walk ? "walk" : "drive",
                plan == null ? null : ReasonText.PlanLabel(plan));
        }).ToArray();
    }
}
