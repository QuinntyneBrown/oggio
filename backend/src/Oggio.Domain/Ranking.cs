using System.Globalization;
namespace Oggio.Domain;

public static class Ranking
{
    public static Pick[] ForDay(Household family, DateOnly date, DateTimeOffset now, IEnumerable<Candidate> events)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.Home!.Zone);
        DateTime Local(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone).DateTime;
        var today = DateOnly.FromDateTime(Local(now));
        var walk = family.Answer("cars") == "None";
        var limit = walk ? 20 : family.Answer("drive") switch
        {
            "15 minutes" => 15,
            "30 minutes" => 30,
            "60 minutes" => 60,
            "90+ minutes" => 120,
            _ => 0
        };
        var ages = family.Answers.Where(x => x.Key.StartsWith("child", StringComparison.Ordinal) && x.Key.EndsWith("-age", StringComparison.Ordinal))
            .Select(x => int.Parse(x.Value[0], CultureInfo.InvariantCulture)).ToArray();
        var scored = new List<(double Score, DateTimeOffset Start, Pick Pick)>();
        foreach (var (item, minutes) in events)
        {
            var start = Local(item.Start);
            var verified = item.VerifiedAt is { } check && check <= now && DateOnly.FromDateTime(Local(check)) == today;
            if (DateOnly.FromDateTime(start) != date || item.Start.AddMinutes(-minutes) < now || item.End <= item.Start ||
               date == today && !verified || minutes > limit || ages.Any(age => age < item.MinAge || age > item.MaxAge) ||
               Conflicts(family.Plans, Local(item.Start.AddMinutes(-minutes)), Local(item.End.AddMinutes(minutes)))) continue;
            var matches = family.Answers.Where(a => a.Key.EndsWith("-interests", StringComparison.Ordinal))
                .SelectMany(a => a.Value.Intersect(item.Interests).Select(interest => (Name: family.Answer(a.Key.Replace("-interests", "-name")), Interest: interest))).ToList();
            var ageHours = item.VerifiedAt is { } at ? (now - at).TotalHours : 168;
            var score = 50 + Math.Min(3, matches.Count) * 24 - 30d * minutes / limit +
                (item.Price == 0 ? 12 : item.Price is null ? 0 : -Math.Min(20, (double)item.Price / 3)) + Math.Max(0, 12 - ageHours / 4);
            if (score < 35) continue;
            var mode = walk ? "walk" : "drive";
            var reason = matches.Count > 0 ? $"{matches[0].Name} loves {matches[0].Interest.ToLowerInvariant()}, a {minutes}-minute {mode} away." :
                $"A {minutes}-minute {mode} that fits your schedule.";
            string Time(DateTime value) => value.ToString("h:mm tt", CultureInfo.InvariantCulture);
            var when = item.UnknownEnd ? $"{Time(start)} · end unlisted" : $"{Time(start)} – {Time(Local(item.End))}";
            var price = item.Price switch { 0 => "Free", null => "Check price", _ => $"${item.Price:0.##}" };
            scored.Add((score, item.Start, new(item.Title, when, item.Venue, minutes, mode, price, item.Url, reason, verified && !item.Sample, item.Sample, item.Sample ? "Sample" : Confidence.Label(date.DayNumber - today.DayNumber, TimeSpan.FromHours(ageHours), item.Sources))));
        }
        return scored.OrderByDescending(x => x.Score).ThenBy(x => x.Start).ThenBy(x => x.Pick.Title, StringComparer.Ordinal).Take(2).Select(x => x.Pick).ToArray();
    }

    private static bool Conflicts(Commitment[] plans, DateTime leave, DateTime back)
    {
        for (var date = leave.Date; date <= back.Date; date = date.AddDays(1))
        {
            foreach (var plan in plans.Where(x => x.Day == date.DayOfWeek.ToString()))
            {
                var begin = date + TimeSpan.Parse(plan.Start, CultureInfo.InvariantCulture);
                var end = date + TimeSpan.Parse(plan.End, CultureInfo.InvariantCulture);
                if (leave < end && back > begin) return true;
            }
        }
        return false;
    }
}
