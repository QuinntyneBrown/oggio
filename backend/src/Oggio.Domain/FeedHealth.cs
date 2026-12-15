namespace Oggio.Domain;

// At most one baseline per UTC day. Frequent rechecks of a busy source should
// not crowd out yesterday's counts or mask a sudden drop on the next pass.
public record FeedHealth(DateTimeOffset Attempt, DateTimeOffset? AsOf, int Failures, string? Failure,
    int Upcoming, int NextWeek, int NextMonth, int Classified, int Venues, int Categories, DateTimeOffset? LastStart,
    FeedHealth.DailyCount[] History)
{
    public record DailyCount(DateOnly Day, int Count);
    public int FailedDetails { get; init; }
    public int DeferredDetails { get; init; }
    public int UncertainHours { get; init; }
    public int MissingAudiences { get; init; }
    public int EarlierAudiences { get; init; }
    public int OlderRecords { get; init; }

    public static FeedHealth Success(FeedSnapshot snapshot, FeedHealth? previous)
    {
        var now = snapshot.CheckedAt;
        var upcoming = snapshot.Listings.Where(l => l != null && l.Start >= now).ToArray();
        var month = upcoming.Where(l => l.Start < now.AddDays(30)).ToArray();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var previousDays = previous?.History ?? [];
        var peak = Math.Max(month.Length, previousDays.LastOrDefault(h => h.Day == today)?.Count ?? 0);
        var history = previousDays.Where(h => h.Day < today && today.DayNumber - h.Day.DayNumber <= 14)
            .Append(new(today, peak)).ToArray();
        return new(now, snapshot.AsOf(), 0, null, upcoming.Length, month.Count(l => l.Start < now.AddDays(7)),
            month.Length, month.Count(l => l.Interests.Length > 0), month.Select(l => l.Venue).Distinct().Count(),
            month.Select(l => l.Category).OfType<string>().Distinct().Count(), upcoming.Max(l => (DateTimeOffset?)l.Start), history)
        {
            FailedDetails = snapshot.Details?.Failed ?? 0, DeferredDetails = snapshot.Details?.Deferred ?? 0,
            UncertainHours = upcoming.Count(l => l.HoursUncertain),
            MissingAudiences = snapshot.Details?.MissingAudiences ?? 0,
            EarlierAudiences = snapshot.Details?.Validators?.Values.Count(v => v?.AudienceUntil > now) ?? 0,
            OlderRecords = upcoming.Count(l => l.NeedsAvailabilityCheck(now))
        };
    }

    public static FeedHealth Failed(FeedHealth? previous, DateTimeOffset now, string reason) =>
        previous == null ? new(now, null, 1, reason, 0, 0, 0, 0, 0, 0, null, []) :
            previous with { Attempt = now, Failures = previous.Failures + 1, Failure = reason };

    public string Status(DateTimeOffset now)
    {
        if (AsOf == null) return "missing";
        if (!Verification.Fresh(AsOf.Value, now)) return "stale";
        if (Failures > 0) return "failed";
        if (FailedDetails > 0) return "partial";
        if (Upcoming == 0 || LastStart < now) return "empty";
        if (NextMonth == 0) return "no-near-dates";
        var prior = History.SkipLast(1).Select(h => h.Count).Order().ToArray();
        var baseline = Math.Max(History.LastOrDefault()?.Count ?? 0, prior.Length == 0 ? 0 : prior[prior.Length / 2]);
        if (baseline >= 10 && NextMonth <= baseline / 4) return "drop";
        return MissingAudiences > 0 || EarlierAudiences > 0 || OlderRecords == Upcoming ? "partial" : "ok";
    }
}
