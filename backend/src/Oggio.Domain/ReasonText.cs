using System.Globalization;
using System.Text.RegularExpressions;

namespace Oggio.Domain;

public static class ReasonText
{
    private const int Limit = 135;

    private static string Plain(string text)
    {
        var unmarked = Regex.Replace(text, @"<[^<>]*>|[<>]", "");
        return Regex.Replace(unmarked, @"\s+", " ").Trim();
    }

    // A title can contain several sentences. Keep its full punctuation in the tag only.
    private static string Phrase(string text)
    {
        var words = Regex.Replace(text, @"[.!?…。！？]+(?=[\p{Pe}\p{Pf}'""]*(?: |$))", "");
        return Regex.Replace(words, @"[!?…。！？]+", " ").Trim();
    }

    public static string PlanLabel(Commitment plan) => Plain(plan.Who == "Everyone"
        ? plan.Name
        : $"{plan.Who}’s {plan.Name}");

    public static (string Reason, string? AfterPlan) For((string? Name, string? Interest) match, int minutes,
        string mode, DateTimeOffset start, TimeZoneInfo zone, Commitment[] plans)
    {
        var name = Phrase(Plain(match.Name ?? ""));
        var interest = Phrase(Plain(match.Interest ?? "")).ToLowerInvariant();
        var reason = name.Length > 0 && interest.Length > 0
            ? $"{name} loves {interest}, a {minutes}-minute {mode} away."
            : $"A {minutes}-minute {mode} that fits your schedule.";
        return Compose(reason, RecentPlan(start, zone, plans));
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

    private static (string Reason, string? AfterPlan) Compose(string reason, Commitment? recent)
    {
        if (recent is null) return (Shorten(reason, Limit), null);
        var title = Plain(recent.Name);
        var words = Phrase(title);
        if (words.Length == 0) return (Shorten(reason, Limit), null);

        var prefix = reason + " It starts after ";
        var space = Limit - prefix.Length;
        if (space < 2) return (Shorten(reason, Limit), title);
        var who = recent.Who == "Everyone" ? "" : Phrase(Plain(recent.Who));
        const string possessive = "’s ";
        var available = space - possessive.Length;
        if (who.Length > 0 && available >= 4)
        {
            // If a long attendee would crowd out the entire title, share the space.
            if (who.Length + 2 > available)
                who = Shorten(who, available - Math.Min(available / 2, words.Length + 1));
            prefix += who + possessive;
        }
        return (prefix + Shorten(words + ".", Limit - prefix.Length), title);
    }

    private static string Shorten(string text, int limit)
    {
        if (text.Length <= limit) return text;
        var boundary = StringInfo.ParseCombiningCharacters(text).Last(index => index < limit);
        var space = text[..boundary].LastIndexOf(' ');
        if (space > 0 && text[boundary] != ' ') boundary = space;
        return text[..boundary].TrimEnd() + "…";
    }
}
