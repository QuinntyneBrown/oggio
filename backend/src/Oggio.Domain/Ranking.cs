using System.Globalization;
namespace Oggio.Domain;

public static class Ranking
{
    public static double Score(int matches, int minutes, int limit, decimal? price, double ageHours)
    {
        var cost = price == 0 ? 12 : price is null ? 0 : -Math.Min(20, (double)price / 3);
        var freshness = Math.Max(0, 12 - ageHours / 4);
        return 50 + Math.Min(3, matches) * 24 - 30d * minutes / limit + cost + freshness;
    }

    public static Pick[] ForDay(Household family, DateOnly date, DateTimeOffset now, IEnumerable<Candidate> events,
        IReadOnlyDictionary<Guid, int>? buffers = null)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.Home!.Zone);
        DateTime Local(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone).DateTime;
        var today = DateOnly.FromDateTime(Local(now));
        var walk = family.Answer("cars") == "None";
        var limit = family.TravelLimit();
        var ages = family.Answers.Where(x => x.Key.StartsWith("child", StringComparison.Ordinal) && x.Key.EndsWith("-age", StringComparison.Ordinal))
            .Select(x => int.Parse(x.Value[0], CultureInfo.InvariantCulture)).ToArray();
        var scored = new List<(double Score, DateTimeOffset Start, Pick Pick)>();
        foreach (var (item, minutes) in events)
        {
            var start = Local(item.Start);
            var verified = item.VerifiedAt is { } check && check <= now && DateOnly.FromDateTime(Local(check)) == today;
            var leave = item.Start.AddMinutes(-minutes);
            if (DateOnly.FromDateTime(start) != date || leave < now || item.End <= item.Start ||
               date == today && !verified || minutes > limit || ages.Any(age => age < item.MinAge || age > item.MaxAge) ||
               Conflicts(family.Plans, buffers, zone, leave, item.End.AddMinutes(minutes))) continue;
            var matches = family.Answers.Where(a => a.Key.EndsWith("-interests", StringComparison.Ordinal))
                .SelectMany(a => a.Value.Intersect(item.Interests).Select(interest => (Name: family.Answer(a.Key.Replace("-interests", "-name")), Interest: interest))).ToList();
            var ageHours = item.VerifiedAt is { } at ? (now - at).TotalHours : 168;
            var score = Score(matches.Count, minutes, limit, item.Price, ageHours);
            if (score < 35) continue;
            var mode = walk ? "walk" : "drive";
            var reason = matches.Count > 0 ? $"{matches[0].Name} loves {matches[0].Interest.ToLowerInvariant()}, a {minutes}-minute {mode} away." :
                $"A {minutes}-minute {mode} that fits your schedule.";
            string Time(DateTime value) => value.ToString("h:mm tt", CultureInfo.InvariantCulture);
            var when = item.UnknownEnd ? $"{Time(start)} · end unlisted" : $"{Time(start)} – {Time(Local(item.End))}";
            var price = item.Price switch { 0 => "Free", null => "Check price", _ => $"${item.Price:0.##}" };
            scored.Add((score, item.Start, new(item.Title, when, item.Venue, minutes, mode, price, item.Url, ReasonText.For(reason, start, family.Plans), verified && !item.Sample, item.Sample, item.Sample ? "Sample" : Confidence.Label(date.DayNumber - today.DayNumber, TimeSpan.FromHours(ageHours), item.Sources),
                item.ImagePath?.StartsWith("/images/", StringComparison.Ordinal) == true ? item.ImagePath : null)));
        }
        return scored.OrderByDescending(x => x.Score).ThenBy(x => x.Start).ThenBy(x => x.Pick.Title, StringComparer.Ordinal).Take(2).Select(x => x.Pick).ToArray();
    }

    private static bool Conflicts(Commitment[] plans, IReadOnlyDictionary<Guid, int>? buffers,
        TimeZoneInfo zone, DateTimeOffset leave, DateTimeOffset back)
    {
        foreach (var plan in plans)
        {
            var buffer = TimeSpan.FromMinutes(buffers?[plan.Id] ?? 15);
            // Travel takes elapsed minutes. Only the weekly plan uses the household's wall clock.
            var from = leave - buffer;
            var until = back + buffer;
            var last = TimeZoneInfo.ConvertTime(until, zone).Date;
            for (var date = TimeZoneInfo.ConvertTime(from, zone).Date; date <= last; date = date.AddDays(1))
            {
                if (plan.Day != date.DayOfWeek.ToString()) continue;
                var begin = Occurrences(date + TimeSpan.Parse(plan.Start, CultureInfo.InvariantCulture), zone);
                var end = Occurrences(date + TimeSpan.Parse(plan.End, CultureInfo.InvariantCulture), zone);
                if (begin.First == end.First) continue;
                if (from < end.First && until > begin.First || from < end.Last && until > begin.Last) return true;
            }
        }
        return false;
    }

    private static (DateTimeOffset First, DateTimeOffset Last) Occurrences(DateTime local, TimeZoneInfo zone)
    {
        // Clip a skipped hour to the next real minute. Check both occurrences of a repeated hour.
        while (zone.IsInvalidTime(local)) local = local.AddMinutes(1);
        if (zone.IsAmbiguousTime(local))
        {
            var offsets = zone.GetAmbiguousTimeOffsets(local);
            return (new(local, offsets.Max()), new(local, offsets.Min()));
        }
        var instant = new DateTimeOffset(local, zone.GetUtcOffset(local));
        return (instant, instant);
    }
}
