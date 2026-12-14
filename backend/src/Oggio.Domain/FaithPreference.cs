using System.Text.RegularExpressions;
namespace Oggio.Domain;

public record FaithPreference(string[] Keywords, string? Day = null, TimeOnly From = default, TimeOnly Until = default)
{
    public int Adjustment(string title, DateTime leave, DateTime back)
    {
        // Match whole words, so "Eastern" doesn't count as "Easter".
        var bonus = Regex.Split(title, @"[^\p{L}\p{N}]+")
            .Intersect(Keywords, StringComparer.OrdinalIgnoreCase).Any() ? 10 : 0;
        if (Day is null) return bonus;
        // A round trip can overlap the window even when the listing itself doesn't.
        for (var date = leave.Date; date <= back.Date; date = date.AddDays(1))
        {
            if (date.DayOfWeek.ToString() == Day && leave < date + Until.ToTimeSpan() && back > date + From.ToTimeSpan())
                return bonus - 15;
        }
        return bonus;
    }
}
