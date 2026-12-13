using Oggio.Domain;
namespace Oggio.Application.Outings;

public static class Schedule
{
    public static OutingDay[] Build(Household family, Listing[] events, ITravel travel, DateTimeOffset now, int days)
    {
        var home = family.Home ?? throw new ArgumentException("Finish setup first.");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, home.Zone).DateTime);
        var candidates = events.Select(x => new Candidate(x, travel.Minutes(home, x, family.Answer("cars") == "None"))).ToArray();
        return Enumerable.Range(0, days).Select(i => today.AddDays(i)).Select(date =>
            new OutingDay(date, Ranking.ForDay(family, date, now, candidates))).ToArray();
    }
}
