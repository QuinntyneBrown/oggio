namespace Oggio.Application.Collections;

/// <summary>
/// A collection's email updates (L2-339). <c>Every</c> says how often they go. <c>Headline</c> and <c>Intro</c> are for
/// the next email only, and <c>SetAt</c> is when they were written.
/// </summary>
public sealed record CollectionEmails(bool On, string Every)
{
    public const int LongestHeadline = 80;
    public const int LongestIntro = 300;
    public const string Added = "added";
    public const string Weekly = "weekly";
    public const string Monthly = "monthly";
    public static readonly string[] Choices = [Added, Weekly, Monthly];

    private static readonly TimeOnly Evening = new(17, 0);
    private static readonly TimeOnly Morning = new(8, 0);

    public string Headline { get; init; } = "";
    public string Intro { get; init; } = "";
    public DateTimeOffset? SetAt { get; init; }

    /// <summary>The same, without a headline and intro that an email has already used (L2-339 criterion 5).</summary>
    public CollectionEmails Without(IReadOnlySet<long> used) =>
        SetAt is { } at && used.Contains(at.UtcTicks) ? this with { Headline = "", Intro = "", SetAt = null } : this;

    /// <summary>
    /// The first time after <paramref name="now"/> on the zone's clock: every day or Thursday at 17:00, or the first
    /// Monday of a month at 08:00 (L2-337 criterion 1). Neither hour is one the clocks skip or repeat.
    /// </summary>
    public static DateTimeOffset Next(string every, DateTimeOffset now, TimeZoneInfo zone)
    {
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        for (; ; day = day.AddDays(1))
        {
            if (every == Weekly && day.DayOfWeek != DayOfWeek.Thursday) continue;
            if (every == Monthly && (day.DayOfWeek != DayOfWeek.Monday || day.Day > 7)) continue;
            var local = day.ToDateTime(every == Monthly ? Morning : Evening);
            var time = new DateTimeOffset(local, zone.GetUtcOffset(local));
            if (time > now) return time.ToUniversalTime();
        }
    }
}
