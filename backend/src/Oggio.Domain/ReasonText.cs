using System.Globalization;

namespace Oggio.Domain;

public static class ReasonText
{
    private static string Plain(string text) => text.Replace("<", "").Replace(">", "").ReplaceLineEndings(" ");

    public static string PlanLabel(Commitment plan) => Plain(plan.Who == "Everyone"
        ? plan.Name
        : $"{plan.Who}’s {plan.Name}");

    public static (string Reason, string? AfterPlan) For((string? Name, string? Interest) match, int minutes,
        string mode, DateTimeOffset start, TimeZoneInfo zone, Commitment[] plans)
    {
        var reason = match is ({ } name, { } interest)
            ? $"{name} loves {interest.ToLowerInvariant()}, a {minutes}-minute {mode} away."
            : $"A {minutes}-minute {mode} that fits your schedule.";
        var recent = RecentPlan(start, zone, plans);
        return (Compose(reason, recent), recent == null ? null : Plain(recent.Name));
    }

    private static Commitment? RecentPlan(DateTimeOffset start, TimeZoneInfo zone, Commitment[] plans)
    {
        var date = TimeZoneInfo.ConvertTime(start, zone).Date;
        var candidates = from plan in plans
                         from window in plan.WindowsOn(date, zone)
                         where (start - window.End).TotalMinutes is >= 0 and <= 120
                         select new { Plan = plan, window.End };
        return candidates.MaxBy(x => x.End)?.Plan;
    }

    public static string For(string reason, DateTime start, Commitment[] plans) =>
        Compose(reason, RecentPlan(new DateTimeOffset(start.Ticks, TimeSpan.Zero), TimeZoneInfo.Utc, plans));

    private static string Compose(string reason, Commitment? recent)
    {
        var text = Plain(reason);
        if (recent != null) text += $" It starts after {PlanLabel(recent)}.";
        if (text.Length <= 135) return text;

        // Keep the ellipsis inside the budget without breaking a composed character.
        var boundary = StringInfo.ParseCombiningCharacters(text).Last(index => index < 135);
        return text[..boundary].TrimEnd() + "…";
    }
}
