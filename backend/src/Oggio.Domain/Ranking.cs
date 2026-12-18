using System.Globalization;
namespace Oggio.Domain;

public static class Ranking
{
    public static double Score(int matches, int minutes, int limit, decimal? price, double ageHours,
        double priceWeight = 1, double freshnessWeight = 1)
    {
        var cost = price == 0 ? 12 : price is null ? 0 : -Math.Min(20, (double)price / 3);
        var freshness = Math.Max(0, 12 - ageHours / 4);
        return 50 + Math.Min(3, matches) * 24 - 30d * minutes / limit +
            cost * priceWeight + freshness * freshnessWeight;
    }

    public static Pick[] ForDay(Household family, DateOnly date, DateTimeOffset now, IEnumerable<Candidate> events,
        IReadOnlyDictionary<Guid, int>? buffers = null, FaithPreference? faith = null) =>
        Recommend(family, Eligible(family, date, now, events, buffers, faith), []);

    public static IEnumerable<RankedOuting> ForCarousel(Household family, DateTimeOffset now,
        IEnumerable<Candidate> events, IReadOnlyDictionary<Guid, int>? buffers, FaithPreference? faith, bool sitter, bool includeAll = false)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.ReadyHome().Zone);
        return events.GroupBy(e => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(e.Event.Start, zone).DateTime))
            .SelectMany(day => Evaluate(family, day.Key, now, day, buffers, faith, false, sitter, includeAll))
            .OrderByDescending(e => e.Score).ThenBy(e => e.Event.Start);
    }

    public static RankedOuting[] Eligible(Household family, DateOnly date, DateTimeOffset now, IEnumerable<Candidate> events,
        IReadOnlyDictionary<Guid, int>? buffers, FaithPreference? faith, bool childrenStayHome = false) =>
        Evaluate(family, date, now, events, buffers, faith, false, childrenStayHome);

    // Only the occurrences already selected before an edit qualify. Leave their order and the
    // original age decision intact, but never show a withdrawn, expired or conflicting event.
    public static RankedOuting[] RecheckSelection(Household family, DateOnly date, DateTimeOffset now,
        IEnumerable<Candidate> selected, IReadOnlyDictionary<Guid, int> buffers) =>
        Evaluate(family, date, now, selected, buffers, null, true, false);

    private static RankedOuting[] Evaluate(Household family, DateOnly date, DateTimeOffset now, IEnumerable<Candidate> events,
        IReadOnlyDictionary<Guid, int>? buffers, FaithPreference? faith, bool selected, bool childrenStayHome, bool includeAll = false)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.Home!.Zone);
        DateTime Local(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone).DateTime;
        var today = DateOnly.FromDateTime(Local(now));
        var limit = family.TravelLimit();
        var ages = family.Answers.Where(x => x.Key.StartsWith("child", StringComparison.Ordinal) && x.Key.EndsWith("-age", StringComparison.Ordinal))
            .Select(x => int.Parse(x.Value[0], CultureInfo.InvariantCulture)).ToArray();
        var interests = family.Answers.Where(a => a.Key.EndsWith("-interests", StringComparison.Ordinal))
            .SelectMany(a => a.Value.Distinct().Select(interest =>
                (Name: family.Answer(a.Key.Replace("-interests", "-name")), Interest: interest))).ToArray();
        var planned = family.TodayPlansOn(date);
        var scored = new List<RankedOuting>();
        foreach (var (item, minutes) in events)
        {
            var start = Local(item.Start);
            var outdated = item.NeedsAvailabilityCheck(now);
            var verified = !outdated && item.VerifiedAt is { } check && check <= now && DateOnly.FromDateTime(Local(check)) == today;
            var leave = item.Start.AddMinutes(-minutes);
            if (!includeAll && (item.HoursUncertain || item.RegistrationClosed(now) ||
                DateOnly.FromDateTime(start) != date || leave < now || item.End <= item.Start ||
                date == today && !verified || minutes > limit ||
                !selected && !childrenStayHome && !item.FitsAges(ages) ||
                WeeklyClash(family.Plans, buffers, zone, leave, item.End.AddMinutes(minutes)) != null ||
                TodayClash(planned, item, leave, item.End.AddMinutes(minutes)) != null)) continue;

            // L2-309: personalisation filters every suggestion, including a selection kept from earlier today.
            var personal = family.Personal;
            if (!includeAll && !personal.Allows(item, start.Hour, TodayPlan.EventIdOf(item))) continue;

            var matches = 0;
            (string? Name, string? Interest) first = default;
            foreach (var interest in interests)
            {
                if (!item.Interests.Contains(interest.Interest)) continue;
                if (matches++ == 0) first = interest;
            }
            var ageHours = !outdated && item.VerifiedAt is { } at ? (now - at).TotalHours : 168;
            var score = Score(matches, minutes, limit, item.Price, ageHours);
            score += personal.Boost(item);
            if (faith != null) score += faith.Adjustment(item.Title, Local(leave), Local(item.End.AddMinutes(minutes)));
            var label = item.StartConflict != null ? "Check start time" :
                outdated ? "Check availability" :
                Confidence.Label(date.DayNumber - today.DayNumber, TimeSpan.FromHours(ageHours), item.Sources);
            var planId = planned.Length == 0 ? null : planned.FirstOrDefault(p => p.EventId == TodayPlan.EventIdOf(item))?.Id;
            scored.Add(new(item, minutes, score, verified, label, first.Name, first.Interest, planId));
        }
        if (selected) return [.. scored];
        return scored.OrderByDescending(x => x.Score).ThenBy(x => x.Event.Start)
            .ThenBy(x => x.Event.Title, StringComparer.Ordinal).ThenBy(x => x.Event.Venue, StringComparer.Ordinal)
            .ThenBy(x => x.Event.Url, StringComparer.Ordinal).ToArray();
    }

    public static Pick[] Recommend(Household family, RankedOuting[] eligible, IReadOnlyCollection<string> recent,
        IReadOnlySet<string>? mixed = null) => Describe(family, Choose(eligible, recent, mixed));

    public static Pick[] Describe(Household family, RankedOuting[] selected)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family.Home!.Zone);
        var mode = family.Answer("cars") == "None" ? "walk" : "drive";
        string Time(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone).ToString("h:mm tt", CultureInfo.InvariantCulture);
        Pick Project(RankedOuting match)
        {
            var item = match.Event;
            var id = TodayPlan.EventIdOf(item);
            var (reason, afterPlan) = ReasonText.For((match.MatchName, match.MatchInterest), match.Minutes, mode, item.Start, zone, family.Plans);
            var when = item.UnknownEnd ? $"{Time(item.Start)} · end unlisted" : $"{Time(item.Start)} – {Time(item.End)}";
            var price = item.Price switch { 0 => "Free", null => "Check price", _ => FormattableString.Invariant($"${item.Price:0.##}") };
            return new(item.Title, when, item.Venue, match.Minutes, mode, price, item.Url, reason,
                match.VerifiedToday, match.Confidence,
                item.ImagePath?.StartsWith("/images/", StringComparison.Ordinal) == true ? item.ImagePath : null, afterPlan,
                item.Audience, item.Provider, id, match.TodayPlanId, Ages(item));
        }

        return [.. selected.Select(Project)];
    }

    // `mixed` holds the events whose live Oggio score reads "Not for most". It never changes the ranking
    // score. Such an event is recommended only to a household sharing its interest, or already going (L2-127).
    public static RankedOuting[] Choose(RankedOuting[] eligible, IReadOnlyCollection<string> recent,
        IReadOnlySet<string>? mixed = null)
    {
        // Search can show every schedule fit. Recommendations still need the original minimum score.
        var ranked = eligible.TakeWhile(x => x.Score >= 35)
            .Where(x => mixed is not { Count: > 0 } || x.MatchInterest != null || x.TodayPlanId != null ||
                !mixed.Contains(Verification.EventId(x.Event)))
            .OrderByDescending(x => x.TodayPlanId.HasValue).ToArray();
        if (ranked.Length == 0) return [];
        // Already sorted by fit. Prefer an unseen lead, then the least recently featured.
        // Keep the strongest different option on the day, even if it appeared yesterday.
        var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var index = 0;
        foreach (var title in recent) seen[Activity(title)] = ++index;
        var lead = ranked[0];
        var oldest = int.MaxValue;
        foreach (var choice in ranked)
        {
            var position = seen.GetValueOrDefault(Activity(choice.Event.Title));
            if (position >= oldest) continue;
            (lead, oldest) = (choice, position);
            if (position == 0) break;
        }
        var key = Activity(lead.Event.Title);
        var second = ranked.FirstOrDefault(x => x != lead && x.TodayPlanId.HasValue)
            ?? ranked.FirstOrDefault(x => !key.Equals(Activity(x.Event.Title), StringComparison.OrdinalIgnoreCase))
            ?? ranked.FirstOrDefault(x => x != lead);
        return second == null ? [lead] : [lead, second];
    }

    private static string Activity(string title)
    {
        if (title.StartsWith("Leisure Swim:", StringComparison.OrdinalIgnoreCase)) return "Leisure Swim";
        if (title.StartsWith("Leisure Skate:", StringComparison.OrdinalIgnoreCase)) return "Leisure Skate";
        if (title.StartsWith("Shinny:", StringComparison.OrdinalIgnoreCase)) return "Shinny";
        if (title.StartsWith("Open Gym with ", StringComparison.OrdinalIgnoreCase)) return "Open Gym";
        return title;
    }

    private static string Ages(Listing item) => item switch
    {
        { BirthToMonths: int months } => $"Birth to {months} months",
        { MinAge: 0, MaxAge: >= 99 } => "All ages",
        { MaxAge: >= 99 } => $"Ages {item.MinAge}+",
        _ => $"Ages {item.MinAge}–{item.MaxAge}"
    };

    // The planned outing never clashes with its own plan.
    public static TodayPlan? TodayClash(TodayPlan[] planned, Listing item, DateTimeOffset leave, DateTimeOffset back)
    {
        if (planned.Length == 0) return null;
        var id = TodayPlan.EventIdOf(item);
        return planned.FirstOrDefault(plan => plan.EventId != id && plan.Overlaps(leave, back));
    }

    public static Commitment? WeeklyClash(Commitment[] plans, IReadOnlyDictionary<Guid, int>? buffers,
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
                foreach (var (begin, end) in plan.WindowsOn(date, zone))
                    if (from < end && until > begin) return plan;
            }
        }
        return null;
    }
}
